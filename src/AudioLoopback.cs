using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 用 Windows WASAPI 对默认播放设备做 loopback 采集，输出单声道 float 样本（-1..1）。
    /// 不依赖 NAudio 等第三方库，随程序直接编译。
    /// </summary>
    public sealed class WasapiLoopback : IDisposable
    {
        private const uint COINIT_MULTITHREADED = 0x0;
        private const int CLSCTX_ALL = 0x17;
        private const int AUDCLNT_SHAREMODE_SHARED = 0;
        private const uint AUDCLNT_STREAMFLAGS_LOOPBACK = 0x00020000;
        private const uint AUDCLNT_BUFFERFLAGS_SILENT = 0x2;
        private const uint WAVE_FORMAT_PCM = 1;
        private const uint WAVE_FORMAT_IEEE_FLOAT = 3;
        private const uint WAVE_FORMAT_EXTENSIBLE = 0xFFFE;
        private static readonly Guid IID_IAudioClient = new Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2");
        private static readonly Guid IID_IAudioCaptureClient = new Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317");

        private enum SampleFormat
        {
            Float32,
            Pcm16,
            Pcm24,
            Pcm32
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject
        {
        }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr device);
            [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
            [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
            [PreserveSig] int OpenPropertyStore(uint stgmAccess, out IntPtr properties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetState(out int state);
        }

        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioClient
        {
            [PreserveSig] int Initialize(int shareMode, uint streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr format, IntPtr audioSessionGuid);
            [PreserveSig] int GetBufferSize(out uint numBufferFrames);
            [PreserveSig] int GetStreamLatency(out long latency);
            [PreserveSig] int GetCurrentPadding(out uint numPaddingFrames);
            [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closestMatch);
            [PreserveSig] int GetMixFormat(out IntPtr deviceFormat);
            [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
            [PreserveSig] int Start();
            [PreserveSig] int Stop();
            [PreserveSig] int Reset();
            [PreserveSig] int SetEventHandle(IntPtr eventHandle);
            [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
        }

        [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioCaptureClient
        {
            [PreserveSig] int GetBuffer(out IntPtr data, out uint numFrames, out uint flags, out long devicePosition, out long qpcPosition);
            [PreserveSig] int ReleaseBuffer(uint numFramesRead);
            [PreserveSig] int GetNextPacketSize(out uint numFramesInNextPacket);
        }

        [DllImport("ole32.dll")]
        private static extern int CoInitializeEx(IntPtr pvReserved, uint coInit);

        [DllImport("ole32.dll")]
        private static extern void CoUninitialize();

        private Thread _thread;
        private volatile bool _stopRequested;
        private readonly ManualResetEvent _ready = new ManualResetEvent(false);
        private volatile bool _running;
        private string _lastError;
        private bool _readySet;

        private int _sampleRate = 48000;
        private int _channels = 2;
        private int _blockAlign = 8;
        private SampleFormat _sampleFormat = SampleFormat.Float32;

        private byte[] _rawBuffer;
        private float[] _monoBuffer;

        /// <summary>格式初始化完成后，每次拿到一批单声道样本都会在这里回调。</summary>
        public Action<float[], int> SamplesAvailable;

        public int SampleRate { get { return _sampleRate; } }
        public int Channels { get { return _channels; } }
        public string FormatDescription { get; private set; }
        public bool IsRunning { get { return _running; } }
        public string LastError { get { return _lastError; } }

        public void Start()
        {
            if (_thread != null)
                return;

            _ready.Reset();
            _readySet = false;
            _lastError = null;
            _stopRequested = false;
            _running = false;

            _thread = new Thread(CaptureThread);
            _thread.IsBackground = true;
            _thread.Name = "ESP-KeyBoard WASAPI Loopback";
            _thread.Priority = ThreadPriority.AboveNormal;
            _thread.Start();

            if (!_ready.WaitOne(5000))
            {
                _stopRequested = true;
                _thread.Join(1000);
                _thread = null;
                throw new InvalidOperationException("音频回环初始化超时");
            }

            if (!string.IsNullOrEmpty(_lastError))
            {
                string err = _lastError;
                _stopRequested = true;
                _thread.Join(1000);
                _thread = null;
                throw new InvalidOperationException(err);
            }
        }

        public void Stop()
        {
            _stopRequested = true;
            Thread t = _thread;
            if (t != null && t.IsAlive)
                t.Join(2000);
            _thread = null;
            _running = false;
        }

        public void Dispose()
        {
            Stop();
            _ready.Close();
        }

        private static void Check(int hr, string what)
        {
            if (hr < 0)
                throw new COMException(what + " 失败 (HRESULT 0x" + hr.ToString("X8") + ")", hr);
        }

        private void CaptureThread()
        {
            bool comInitialized = false;
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            IAudioClient client = null;
            IAudioCaptureClient capture = null;

            try
            {
                int hr = CoInitializeEx(IntPtr.Zero, COINIT_MULTITHREADED);
                if (hr < 0)
                    Marshal.ThrowExceptionForHR(hr);
                comInitialized = true;

                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                Check(enumerator.GetDefaultAudioEndpoint(0, 0, out device), "获取默认播放设备");

                Guid clientIid = IID_IAudioClient;
                object clientObj;
                Check(device.Activate(ref clientIid, CLSCTX_ALL, IntPtr.Zero, out clientObj), "激活 IAudioClient");
                client = (IAudioClient)clientObj;

                IntPtr formatPtr;
                Check(client.GetMixFormat(out formatPtr), "获取音频混音格式");
                try
                {
                    ParseFormat(formatPtr);
                    Check(client.Initialize(
                        AUDCLNT_SHAREMODE_SHARED,
                        AUDCLNT_STREAMFLAGS_LOOPBACK,
                        10000000,
                        0,
                        formatPtr,
                        IntPtr.Zero), "初始化音频回环");
                }
                finally
                {
                    Marshal.FreeCoTaskMem(formatPtr);
                }

                Guid captureIid = IID_IAudioCaptureClient;
                object captureObj;
                Check(client.GetService(ref captureIid, out captureObj), "获取 IAudioCaptureClient");
                capture = (IAudioCaptureClient)captureObj;

                Check(client.Start(), "启动音频回环");
                _running = true;
                _readySet = true;
                _ready.Set();

                while (!_stopRequested)
                {
                    uint packetFrames;
                    Check(capture.GetNextPacketSize(out packetFrames), "查询回环音频数据");
                    if (packetFrames == 0)
                    {
                        Thread.Sleep(4);
                        continue;
                    }

                    while (packetFrames > 0)
                    {
                        IntPtr data;
                        uint frames;
                        uint flags;
                        long devicePosition;
                        long qpcPosition;
                        Check(capture.GetBuffer(out data, out frames, out flags, out devicePosition, out qpcPosition), "读取回环音频数据");

                        if (frames > 0)
                            ProcessPacket(data, (int)frames, (flags & AUDCLNT_BUFFERFLAGS_SILENT) != 0);

                        Check(capture.ReleaseBuffer(frames), "释放回环音频缓冲");
                        Check(capture.GetNextPacketSize(out packetFrames), "查询回环音频数据");
                    }
                }

                try { client.Stop(); }
                catch { }
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                if (!_readySet)
                    _ready.Set();
            }
            finally
            {
                _running = false;

                if (capture != null)
                {
                    try { Marshal.ReleaseComObject(capture); } catch { }
                }
                if (client != null)
                {
                    try { Marshal.ReleaseComObject(client); } catch { }
                }
                if (device != null)
                {
                    try { Marshal.ReleaseComObject(device); } catch { }
                }
                if (enumerator != null)
                {
                    try { Marshal.ReleaseComObject(enumerator); } catch { }
                }
                if (comInitialized)
                    CoUninitialize();
            }
        }

        private void ParseFormat(IntPtr formatPtr)
        {
            ushort formatTag = (ushort)Marshal.ReadInt16(formatPtr, 0);
            _channels = (ushort)Marshal.ReadInt16(formatPtr, 2);
            _sampleRate = Marshal.ReadInt32(formatPtr, 4);
            _blockAlign = (ushort)Marshal.ReadInt16(formatPtr, 12);
            ushort bitsPerSample = (ushort)Marshal.ReadInt16(formatPtr, 14);

            if (_channels <= 0 || _blockAlign <= 0 || _sampleRate <= 0)
                throw new InvalidOperationException("音频设备返回了无效的混音格式");

            bool isFloat = formatTag == WAVE_FORMAT_IEEE_FLOAT;
            bool isPcm = formatTag == WAVE_FORMAT_PCM;

            if (formatTag == WAVE_FORMAT_EXTENSIBLE)
            {
                ushort cbSize = (ushort)Marshal.ReadInt16(formatPtr, 16);
                if (cbSize >= 22)
                {
                    ushort subFormat = (ushort)Marshal.ReadInt16(formatPtr, 24);
                    isFloat = subFormat == WAVE_FORMAT_IEEE_FLOAT;
                    isPcm = subFormat == WAVE_FORMAT_PCM;
                }
            }

            if (isFloat && bitsPerSample == 32)
                _sampleFormat = SampleFormat.Float32;
            else if (isPcm && bitsPerSample == 16)
                _sampleFormat = SampleFormat.Pcm16;
            else if (isPcm && bitsPerSample == 24)
                _sampleFormat = SampleFormat.Pcm24;
            else if (isPcm && bitsPerSample == 32)
                _sampleFormat = SampleFormat.Pcm32;
            else
                throw new InvalidOperationException("不支持的音频格式: tag=" + formatTag + " bits=" + bitsPerSample);

            FormatDescription = _sampleRate + "Hz / " + _channels + "ch / " + bitsPerSample + "bit " + (isFloat ? "float" : "pcm");
        }

        private void ProcessPacket(IntPtr data, int frames, bool silent)
        {
            if (_monoBuffer == null || _monoBuffer.Length < frames)
                _monoBuffer = new float[Math.Max(frames, 4096)];

            if (silent)
            {
                Array.Clear(_monoBuffer, 0, frames);
            }
            else
            {
                int byteCount = checked(frames * _blockAlign);
                if (_rawBuffer == null || _rawBuffer.Length < byteCount)
                    _rawBuffer = new byte[Math.Max(byteCount, 4096)];

                Marshal.Copy(data, _rawBuffer, 0, byteCount);
                ConvertToMono(frames);
            }

            Action<float[], int> handler = SamplesAvailable;
            if (handler != null)
                handler(_monoBuffer, frames);
        }

        private void ConvertToMono(int frames)
        {
            int bytesPerSample = _blockAlign / _channels;
            for (int f = 0; f < frames; f++)
            {
                int frameOffset = f * _blockAlign;
                float sum = 0f;
                for (int c = 0; c < _channels; c++)
                {
                    int offset = frameOffset + c * bytesPerSample;
                    float v;
                    if (_sampleFormat == SampleFormat.Float32)
                    {
                        v = BitConverter.ToSingle(_rawBuffer, offset);
                    }
                    else if (_sampleFormat == SampleFormat.Pcm16)
                    {
                        v = BitConverter.ToInt16(_rawBuffer, offset) / 32768f;
                    }
                    else if (_sampleFormat == SampleFormat.Pcm24)
                    {
                        int value = _rawBuffer[offset] | (_rawBuffer[offset + 1] << 8) | (_rawBuffer[offset + 2] << 16);
                        if ((value & 0x800000) != 0)
                            value |= unchecked((int)0xFF000000);
                        v = value / 8388608f;
                    }
                    else
                    {
                        v = BitConverter.ToInt32(_rawBuffer, offset) / 2147483648f;
                    }

                    if (float.IsNaN(v) || float.IsInfinity(v))
                        v = 0f;
                    sum += v;
                }
                _monoBuffer[f] = sum / _channels;
            }
        }
    }
}
