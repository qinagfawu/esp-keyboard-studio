using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 只读取全局按键的按下沿（不记录文本、不拦截按键），用于“打字涟漪”效果。
    /// 仅在打字涟漪效果激活时由引擎调用。
    /// </summary>
    public sealed class GlobalKeyWatcher
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private sealed class KeyRef
        {
            public int Vk;
            public byte Usage;
        }

        private static readonly Dictionary<int, byte> VkUsageMap = BuildMap();

        internal static IEnumerable<KeyValuePair<int, byte>> Mappings
        {
            get { return VkUsageMap; }
        }

        private readonly List<KeyRef> _keys = new List<KeyRef>();
        private bool[] _wasDown;

        public GlobalKeyWatcher()
        {
            foreach (KeyValuePair<int, byte> pair in VkUsageMap)
            {
                KeyRef key = new KeyRef();
                key.Vk = pair.Key;
                key.Usage = pair.Value;
                _keys.Add(key);
            }
            _wasDown = new bool[_keys.Count];
            Reset();
        }

        private static Dictionary<int, byte> BuildMap()
        {
            Dictionary<int, byte> map = new Dictionary<int, byte>();
            Add(map, 0x08, 0x2A); // Backspace
            Add(map, 0x09, 0x2B); // Tab
            Add(map, 0x0D, 0x28); // Enter
            Add(map, 0x1B, 0x29); // Esc
            Add(map, 0x20, 0x2C); // Space
            Add(map, 0x21, 0x4B); // PageUp
            Add(map, 0x22, 0x4E); // PageDown
            Add(map, 0x23, 0x4D); // End
            Add(map, 0x24, 0x4A); // Home
            Add(map, 0x25, 0x50); // Left
            Add(map, 0x26, 0x52); // Up
            Add(map, 0x27, 0x4F); // Right
            Add(map, 0x28, 0x51); // Down
            Add(map, 0x2E, 0x4C); // Delete
            Add(map, 0x14, 0x39); // CapsLock
            Add(map, 0x5B, 0xE3); // LWin
            Add(map, 0x5C, 0xE7); // RWin
            Add(map, 0xA0, 0xE1); // LShift
            Add(map, 0xA1, 0xE5); // RShift
            Add(map, 0xA2, 0xE0); // LCtrl
            Add(map, 0xA3, 0xE4); // RCtrl
            Add(map, 0xA4, 0xE2); // LAlt
            Add(map, 0xA5, 0xE6); // RAlt
            Add(map, 0xBA, 0x33); // ;:
            Add(map, 0xBB, 0x2E); // =+
            Add(map, 0xBC, 0x36); // ,<
            Add(map, 0xBD, 0x2D); // -_
            Add(map, 0xBE, 0x37); // .>
            Add(map, 0xBF, 0x38); // /?
            Add(map, 0xC0, 0x35); // `~
            Add(map, 0xDB, 0x2F); // [{
            Add(map, 0xDC, 0x31); // \|
            Add(map, 0xDD, 0x30); // ]}
            Add(map, 0xDE, 0x34); // '"

            // A-Z
            for (int vk = 0x41; vk <= 0x5A; vk++)
                Add(map, vk, (byte)(0x04 + (vk - 0x41)));
            // 1-9, then 0
            for (int vk = 0x31; vk <= 0x39; vk++)
                Add(map, vk, (byte)(0x1E + (vk - 0x31)));
            Add(map, 0x30, 0x27);
            // F1-F12
            for (int i = 0; i < 12; i++)
                Add(map, 0x70 + i, (byte)(0x3A + i));
            return map;
        }

        internal static bool TryGetUsage(int vk, out byte usage)
        {
            return VkUsageMap.TryGetValue(vk, out usage);
        }

        private static void Add(Dictionary<int, byte> map, int vk, byte usage)
        {
            map[vk] = usage;
        }

        public void Reset()
        {
            for (int i = 0; i < _wasDown.Length; i++) _wasDown[i] = false;
            if (GlobalKeyPoller.IsRunning)
                GlobalKeyPoller.Clear();
        }

        /// <summary>把新按下的键的 HID usage 追加到 newUsages。</summary>
        public void PollNewPresses(List<byte> newUsages)
        {
            // 后台高频轮询可用时使用它的按键队列，避免漏掉短按键。
            if (GlobalKeyPoller.IsRunning)
            {
                GlobalKeyPoller.Drain(newUsages);
                return;
            }

            for (int i = 0; i < _keys.Count; i++)
            {
                short state = GetAsyncKeyState(_keys[i].Vk);
                bool down = (state & 0x8000) != 0;
                if (down && !_wasDown[i])
                    newUsages.Add(_keys[i].Usage);
                _wasDown[i] = down;
            }
        }
    }
}
