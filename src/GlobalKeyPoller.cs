using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 后台高频轮询按键状态，把按下沿放入队列。
    /// 不使用全局低级键盘钩子，因此不会进入系统输入链路、不会拖慢其他程序的键盘输入；
    /// 轮询频率约 200Hz，足以捕获很短的按键。只保存 HID usage，不记录文本。
    /// </summary>
    internal static class GlobalKeyPoller
    {
        private const int PollIntervalMs = 4;
        private const int MaxPending = 512;
        private const int MinEdgeGapMs = 80;
        private const int HoldRepeatMs = 160;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static readonly object Sync = new object();
        private static readonly List<byte> Pending = new List<byte>();
        private static readonly bool[] WasDown = new bool[256];
        private static readonly Stopwatch Clock = new Stopwatch();
        private static readonly long[] LastEmitMs = new long[256];
        private static readonly long[] NextRepeatMs = new long[256];
        private static Thread _thread;
        private static volatile bool _running;

        public static bool IsRunning
        {
            get { return _running; }
        }

        /// <summary>指定 HID usage 对应的键当前是否仍按住。用于松开按键后加速淡出。</summary>
        public static bool IsUsageHeld(byte usage)
        {
            if (!_running) return true;
            foreach (KeyValuePair<int, byte> pair in GlobalKeyWatcher.Mappings)
            {
                if (pair.Value == usage)
                    return WasDown[pair.Key];
            }
            return true;
        }

        public static void Start()
        {
            if (_thread != null && _thread.IsAlive) return;
            lock (Sync)
            {
                Pending.Clear();
                Array.Clear(WasDown, 0, WasDown.Length);
                for (int i = 0; i < 256; i++)
                {
                    LastEmitMs[i] = long.MinValue / 4;
                    NextRepeatMs[i] = 0;
                }
            }
            Clock.Restart();
            _running = true;
            _thread = new Thread(PollThread);
            _thread.IsBackground = true;
            _thread.Name = "ESP-KeyBoard key poller";
            _thread.Start();
            Program.Log("key poller started");
        }

        public static void Stop()
        {
            _running = false;
            Thread t = _thread;
            _thread = null;
            if (t != null && t.IsAlive)
                t.Join(500);
            lock (Sync)
            {
                Pending.Clear();
                Array.Clear(WasDown, 0, WasDown.Length);
            }
            Program.Log("key poller stopped");
        }

        public static void Clear()
        {
            lock (Sync)
            {
                Pending.Clear();
            }
        }

        public static void Drain(List<byte> destination)
        {
            lock (Sync)
            {
                if (Pending.Count > 0)
                {
                    destination.AddRange(Pending);
                    Pending.Clear();
                }
            }
        }

        private static void Enqueue(byte usage)
        {
            lock (Sync)
            {
                if (Pending.Count < MaxPending)
                    Pending.Add(usage);
            }
        }

        private static void PollThread()
        {
            while (_running)
            {
                long now = Clock.ElapsedMilliseconds;
                foreach (KeyValuePair<int, byte> pair in GlobalKeyWatcher.Mappings)
                {
                    short state = GetAsyncKeyState(pair.Key);
                    bool down = (state & 0x8000) != 0;
                    if (down)
                    {
                        if (!WasDown[pair.Key])
                        {
                            WasDown[pair.Key] = true;
                            if (now - LastEmitMs[pair.Key] >= MinEdgeGapMs)
                            {
                                LastEmitMs[pair.Key] = now;
                                NextRepeatMs[pair.Key] = now + HoldRepeatMs;
                                Enqueue(pair.Value);
                            }
                            else
                            {
                                NextRepeatMs[pair.Key] = now + HoldRepeatMs;
                            }
                        }
                        else if (now >= NextRepeatMs[pair.Key])
                        {
                            NextRepeatMs[pair.Key] = now + HoldRepeatMs;
                            if (now - LastEmitMs[pair.Key] >= MinEdgeGapMs)
                            {
                                LastEmitMs[pair.Key] = now;
                                Enqueue(pair.Value);
                            }
                        }
                    }
                    else
                    {
                        WasDown[pair.Key] = false;
                    }
                }
                Thread.Sleep(PollIntervalMs);
            }
        }
    }
}
