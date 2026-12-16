using System;
using System.Diagnostics;
using System.Threading;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 后台渲染线程：读取音频/屏幕/按键，生成每颗灯的颜色，再通过
    /// Windows 官方 LampArray 环境光接口提交。Windows 当前未把控制权交给本应用时，
    /// 只更新预览，不向设备写颜色。
    /// </summary>
    public sealed class EffectEngine : IDisposable
    {
        private const double ReconnectIntervalSeconds = 3.0;
        // ESP-KeyBoard 的 HID LampArray 使用 8 灯/条的 LampMultiUpdate 报告；
        // 82 灯完整一帧需要 11 个特征报告。90fps 会产生约 990 报告/秒，接近/超过
        // 设备的 USB 控制传输能力，表现为下半部分灯光停止刷新。60fps 留出足够余量。
        private const double MaxRenderFps = 60.0;

        private readonly AppSettings _settings;
        private readonly SpectrumAnalyzer _analyzer;

        private Thread _thread;
        private volatile bool _stopRequested;
        private volatile bool _reconnectRequested;

        private WinRtLampArray _lamp;
        private ScreenSampler _screen;
        private KeyboardLayout _layout;

        private IEffect _effect = EffectRegistry.Find(EffectRegistry.DefaultId);
        private string _currentEffectId = EffectRegistry.DefaultId;
        private Theme _theme = Themes.Find("neon");
        private string _currentThemeId = "neon";
        private RgbColor _currentCustom = new RgbColor(255, 120, 40);

        private readonly RgbColor[] _renderColors = new RgbColor[KeyboardLayout.ExpectedLampCount];
        private readonly RgbColor[] _previewColors = new RgbColor[KeyboardLayout.ExpectedLampCount];
        private readonly object _previewLock = new object();
        private readonly float[] _bands = new float[SpectrumAnalyzer.BandCount];
        private readonly EffectContext _context = new EffectContext();

        private volatile bool _connected;
        private volatile bool _available;
        private volatile string _deviceError = string.Empty;
        private volatile string _deviceName = string.Empty;
        private volatile int _fps;
        private volatile int _deviceMaxFps;
        private const int MaxDeviceUpdateFps = 30;
        private const long DeviceUpdateIntervalMs = 33;
        private long _lastDeviceUpdateMs = long.MinValue;

        private float _time;
        private float _animationTime;
        private double _frameIntervalMs = 1000.0 / 60.0;
        private float _lastScreenSampleTime = -1f;
        private int _lastLoggedAvailability = -1;
        private int _lastSensitivity = -1;
        private int _lastSmoothing = -1;
        private readonly Stopwatch _clock = new Stopwatch();
        private long _fpsWindowStart;
        private int _fpsFrames;

        public bool IsConnected { get { return _connected; } }
        public bool IsAvailable { get { return _available; } }
        public string DeviceError { get { return _deviceError; } }
        public string DeviceName { get { return _deviceName; } }
        public KeyboardLayout Layout { get { return _layout; } }
        public Theme CurrentTheme { get { return _theme; } }
        public int Fps { get { return _fps; } }
        public int DeviceMaxFps { get { return _deviceMaxFps; } }
        public int DeviceUpdateFpsLimit { get { return MaxDeviceUpdateFps; } }
        public bool IsRunning { get { return _thread != null && _thread.IsAlive; } }

        public EffectEngine(AppSettings settings, SpectrumAnalyzer analyzer)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            if (analyzer == null) throw new ArgumentNullException("analyzer");
            _settings = settings;
            _analyzer = analyzer;
        }

        public void Start()
        {
            if (_thread != null) return;
            _stopRequested = false;
            _clock.Start();
            _thread = new Thread(ThreadMain);
            _thread.IsBackground = true;
            _thread.Name = "ESP-KeyBoard effect engine";
            _thread.Priority = ThreadPriority.AboveNormal;
            _thread.Start();
        }

        public void Stop()
        {
            _stopRequested = true;
            Thread t = _thread;
            if (t != null && t.IsAlive)
                t.Join(2500);
            _thread = null;
        }

        public void RequestReconnect()
        {
            _reconnectRequested = true;
        }

        public void CopyPreviewColors(RgbColor[] destination)
        {
            if (destination == null) return;
            lock (_previewLock)
            {
                int n = Math.Min(destination.Length, _previewColors.Length);
                Array.Copy(_previewColors, destination, n);
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private void ThreadMain()
        {
            _lamp = new WinRtLampArray();
            _screen = new ScreenSampler();
            _fpsWindowStart = _clock.ElapsedMilliseconds;
            double lastTime = _clock.Elapsed.TotalSeconds;
            double nextConnectTime = 0.0;

            try
            {
                TryConnect();
                nextConnectTime = _clock.Elapsed.TotalSeconds + ReconnectIntervalSeconds;

                while (!_stopRequested)
                {
                    Stopwatch frameWatch = Stopwatch.StartNew();
                    double now = _clock.Elapsed.TotalSeconds;
                    double dt = now - lastTime;
                    if (dt < 0.0) dt = 0.0;
                    if (dt > 0.25) dt = 0.25;
                    lastTime = now;
                    _time += (float)dt;

                    try
                    {
                        if (_reconnectRequested)
                        {
                            _reconnectRequested = false;
                            DisconnectDevice();
                            TryConnect();
                            nextConnectTime = _clock.Elapsed.TotalSeconds + ReconnectIntervalSeconds;
                        }
                        else if (!_connected && _clock.Elapsed.TotalSeconds >= nextConnectTime)
                        {
                            TryConnect();
                            nextConnectTime = _clock.Elapsed.TotalSeconds + ReconnectIntervalSeconds;
                        }

                        string effectId;
                        string themeId;
                        int brightness;
                        int speed;
                        int sensitivity;
                        int smoothing;
                        bool flip;
                        RgbColor custom;
                        string text;

                        lock (_settings)
                        {
                            effectId = _settings.EffectId;
                            themeId = _settings.ThemeId;
                            brightness = _settings.Brightness;
                            speed = _settings.Speed;
                            sensitivity = _settings.Sensitivity;
                            smoothing = _settings.Smoothing;
                            flip = _settings.Flip;
                            custom = _settings.Custom;
                            text = _settings.Text ?? string.Empty;
                        }

                        if (sensitivity != _lastSensitivity || smoothing != _lastSmoothing)
                        {
                            _analyzer.SetParameters(SensitivityToGain(sensitivity), SmoothingToDecay(smoothing));
                            _lastSensitivity = sensitivity;
                            _lastSmoothing = smoothing;
                        }

                        IEffect wantedEffect = EffectRegistry.Find(effectId);
                        if (wantedEffect.Id != _currentEffectId)
                        {
                            _effect = wantedEffect;
                            _effect.Reset();
                            _currentEffectId = _effect.Id;
                        }

                        if (themeId != _currentThemeId || custom.R != _currentCustom.R || custom.G != _currentCustom.G || custom.B != _currentCustom.B)
                        {
                            _theme = Themes.Find(themeId, custom);
                            _currentThemeId = themeId;
                            _currentCustom = custom;
                        }

                        float bass, overall, beat;
                        _analyzer.Snapshot(_bands, out bass, out overall, out beat);

                        float speedFactor = SpeedToFactor(speed);
                        _animationTime += (float)dt * speedFactor;

                        _context.Layout = _layout;
                        _context.Theme = _theme;
                        _context.Time = _time;
                        _context.AnimationTime = _animationTime;
                        _context.DeltaTime = (float)dt;
                        _context.Speed = speedFactor;
                        _context.Smoothing = smoothing / 100f;
                        _context.Flip = flip;
                        _context.Bands = _bands;
                        _context.Bass = bass;
                        _context.Overall = overall;
                        _context.Beat = beat;
                        _context.Screen = _screen;
                        _context.Text = text;

                        if (_effect.NeedsScreen && _layout != null &&
                            _time - _lastScreenSampleTime >= 0.032f)
                        {
                            _screen.Update();
                            _lastScreenSampleTime = _time;
                        }

                        for (int i = 0; i < _renderColors.Length; i++)
                            _renderColors[i] = RgbColor.Black;

                        if (_layout != null)
                            _effect.Render(_context, _renderColors);

                        float brightnessScale = brightness / 100f;
                        for (int i = 0; i < _renderColors.Length; i++)
                            _renderColors[i] = _renderColors[i].Scale(brightnessScale);

                        lock (_previewLock)
                        {
                            Array.Copy(_renderColors, _previewColors, _renderColors.Length);
                        }

                        if (_connected && _layout != null)
                        {
                            // 82 灯/帧会产生 11 个 HID 报告；按 30Hz 写入键盘，给 USB 控制传输留出余量，
                            // 预览/渲染仍按 60fps 更新。重连后的第一帧立即写入。
                            long nowMs = _clock.ElapsedMilliseconds;
                            if (_lastDeviceUpdateMs == long.MinValue ||
                                nowMs - _lastDeviceUpdateMs >= DeviceUpdateIntervalMs)
                            {
                                _lastDeviceUpdateMs = nowMs;
                                bool ok = _lamp.UpdateColors(_renderColors);
                                _available = _lamp.IsAvailable;
                                if (!string.IsNullOrEmpty(_lamp.LastError))
                                    _deviceError = _lamp.LastError;
                                else if (ok)
                                    _deviceError = string.Empty;
                            }
                        }
                        else
                        {
                            _available = false;
                        }

                        _fpsFrames++;
                        long elapsedMs = _clock.ElapsedMilliseconds - _fpsWindowStart;
                        if (elapsedMs >= 1000)
                        {
                            _fps = (int)Math.Round(_fpsFrames * 1000.0 / elapsedMs);
                            _fpsFrames = 0;
                            _fpsWindowStart = _clock.ElapsedMilliseconds;
                        }
                    }
                    catch (Exception ex)
                    {
                        Program.Log("engine exception: " + ex.ToString());
                        _deviceError = UnwrapMessage(ex);
                        DisconnectDevice();
                        nextConnectTime = _clock.Elapsed.TotalSeconds + ReconnectIntervalSeconds;
                    }

                    int availability = _available ? 1 : 0;
                    if (availability != _lastLoggedAvailability)
                    {
                        _lastLoggedAvailability = availability;
                        Program.Log("availability=" + availability +
                            " foreground=" + (WindowUtil.IsCurrentProcessForeground() ? 1 : 0) +
                            " connected=" + (_connected ? 1 : 0));
                    }

                    // 精确等到目标帧间隔。整数 Thread.Sleep 会多睡约 1ms，导致 10ms 的目标只能跑 94fps 左右；
                    // 这里先粗睡到剩余约 1ms，再用少量自旋补齐，尽量贴近键盘硬件允许的最小刷新间隔。
                    double remaining = _frameIntervalMs - frameWatch.Elapsed.TotalMilliseconds;
                    if (remaining > 1.0)
                        Thread.Sleep((int)(remaining - 1.0));
                    while (_frameIntervalMs - frameWatch.Elapsed.TotalMilliseconds > 0.0)
                        Thread.SpinWait(100);
                }
            }
            finally
            {
                _connected = false;
                _available = false;
                try { if (_lamp != null) _lamp.Dispose(); } catch { }
                try { if (_screen != null) _screen.Dispose(); } catch { }
            }
        }

        private void TryConnect()
        {
            if (_lamp == null) return;
            _layout = null;
            _connected = false;
            _available = false;
            _lastDeviceUpdateMs = long.MinValue;

            bool ok = _lamp.Connect();
            if (!ok)
            {
                _deviceError = _lamp.LastError ?? "未找到 ESP-KeyBoard";
                return;
            }

            try
            {
                KeyboardLayout layout = KeyboardLayout.Build(_lamp);
                _layout = layout;
                _deviceName = _lamp.DeviceName ?? string.Empty;
                _connected = true;
                _available = _lamp.IsAvailable;
                _deviceError = string.Empty;
                UpdateFrameInterval();
            }
            catch (Exception ex)
            {
                _deviceError = UnwrapMessage(ex);
                _layout = null;
                _connected = false;
                _available = false;
                try { _lamp.Disconnect(); } catch { }
            }
        }

        private void DisconnectDevice()
        {
            _connected = false;
            _available = false;
            _layout = null;
            if (_lamp != null)
            {
                try { _lamp.Disconnect(); } catch { }
            }
        }

        private static float SensitivityToGain(int sensitivity)
        {
            int s = Math.Max(0, Math.Min(100, sensitivity));
            return 0.75f * (float)Math.Pow(16.0, s / 100.0);
        }

        private static float SmoothingToDecay(int smoothing)
        {
            int s = Math.Max(0, Math.Min(100, smoothing));
            return 0.70f + (s / 100f) * 0.285f;
        }

        private void UpdateFrameInterval()
        {
            double minInterval = 0.0;
            try
            {
                if (_lamp != null && _lamp.IsConnected)
                    minInterval = _lamp.MinUpdateIntervalMs;
            }
            catch
            {
                minInterval = 0.0;
            }

            if (minInterval > 0.0)
            {
                _frameIntervalMs = Math.Max(minInterval, 1000.0 / MaxRenderFps);
                _deviceMaxFps = (int)Math.Round(1000.0 / minInterval);
            }
            else
            {
                _frameIntervalMs = 1000.0 / 60.0;
                _deviceMaxFps = 0;
            }
        }

        private static float SpeedToFactor(int speed)
        {
            int s = Math.Max(0, Math.Min(100, speed));
            return 0.2f + (s / 100f) * 2.2f;
        }

        private static string UnwrapMessage(Exception ex)
        {
            while (ex is System.Reflection.TargetInvocationException && ex.InnerException != null)
                ex = ex.InnerException;
            if (ex is AggregateException && ex.InnerException != null)
                ex = ex.InnerException;
            return ex.Message;
        }
    }
}
