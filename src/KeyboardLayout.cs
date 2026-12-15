using System;
using System.Collections.Generic;

namespace EspKeyboardStudio
{
    /// <summary>
    /// ESP-KeyBoard 82 键（6 行 x 15 列矩阵）的物理布局与键位映射。
    /// 位置来自官方 LampArray.GetLampInfo()；键位表来自 ESP-KeyBoard 开源固件
    /// 的标准 keymap，用于让频谱、涟漪等效果按真实键位对齐。
    /// </summary>
    public sealed class KeyboardLayout
    {
        public const int ExpectedLampCount = 82;
        public const int RowCount = 6;
        public const int ColumnCount = 15;

        private static readonly int[] RowCounts = new int[] { 14, 15, 15, 14, 14, 10 };

        // 每行中实际存在的矩阵列（从左到右），与 RowUsages 一一对应。
        private static readonly int[][] RowColumns = new int[][]
        {
            new int[] { 0, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 },
            new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 },
            new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 },
            new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14 },
            new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14 },
            new int[] { 0, 1, 2, 5, 8, 9, 10, 11, 12, 14 }
        };

        // HID Keyboard/Keypad USB usage IDs. 0 表示没有标准 HID 键码（Fn/MO(1)）。
        private static readonly byte[][] RowUsages = new byte[][]
        {
            new byte[] { 0x29, 0x3A, 0x3B, 0x3C, 0x3D, 0x3E, 0x3F, 0x40, 0x41, 0x42, 0x43, 0x44, 0x45, 0x4C },
            new byte[] { 0x35, 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x2D, 0x2E, 0x2A, 0x4A },
            new byte[] { 0x2B, 0x14, 0x1A, 0x08, 0x15, 0x17, 0x1C, 0x18, 0x0C, 0x12, 0x13, 0x2F, 0x30, 0x31, 0x4B },
            new byte[] { 0x39, 0x04, 0x16, 0x07, 0x09, 0x0A, 0x0B, 0x0D, 0x0E, 0x0F, 0x33, 0x34, 0x28, 0x4E },
            new byte[] { 0xE1, 0x1D, 0x1B, 0x06, 0x19, 0x05, 0x11, 0x10, 0x36, 0x37, 0x38, 0xE5, 0x52, 0x4D },
            new byte[] { 0xE0, 0xE3, 0xE2, 0x2C, 0xE6, 0x00, 0xE4, 0x50, 0x51, 0x4F }
        };

        public int LedCount { get; private set; }
        public LampPosition[] Lamps { get; private set; }
        public int[] RowOfLed { get; private set; }
        public int[] ColumnOfLed { get; private set; }
        public byte[] UsageOfLed { get; private set; }
        private Dictionary<byte, int> _usageToLed;

        private KeyboardLayout()
        {
            _usageToLed = new Dictionary<byte, int>();
        }

        public static KeyboardLayout Build(WinRtLampArray lamp)
        {
            if (lamp == null) throw new ArgumentNullException("lamp");
            if (!lamp.IsConnected) throw new InvalidOperationException("键盘未连接");
            if (lamp.Positions.Count != ExpectedLampCount)
                throw new InvalidOperationException("当前布局需要 " + ExpectedLampCount + " 个灯珠，但设备返回 " + lamp.Positions.Count + " 个");

            KeyboardLayout layout = new KeyboardLayout();
            layout.LedCount = ExpectedLampCount;
            layout.Lamps = new LampPosition[ExpectedLampCount];
            layout.RowOfLed = new int[ExpectedLampCount];
            layout.ColumnOfLed = new int[ExpectedLampCount];
            layout.UsageOfLed = new byte[ExpectedLampCount];

            for (int i = 0; i < ExpectedLampCount; i++)
            {
                LampPosition src = lamp.Positions[i];
                LampPosition p = new LampPosition();
                p.Index = i;
                p.X = src.X;
                p.Y = src.Y;
                p.Z = src.Z;
                p.XNorm = src.XNorm;
                p.YNorm = src.YNorm;
                layout.Lamps[i] = p;
            }

            int start = 0;
            for (int row = 0; row < RowCount; row++)
            {
                int count = RowCounts[row];
                if (RowUsages[row].Length != count || RowColumns[row].Length != count)
                    throw new InvalidOperationException("布局表内部不一致");

                int[] order = new int[count];
                for (int i = 0; i < count; i++) order[i] = start + i;

                // 同一行内按物理 X 从左到右排序。
                Array.Sort(order, delegate(int a, int b)
                {
                    int cmp = layout.Lamps[a].X.CompareTo(layout.Lamps[b].X);
                    if (cmp == 0) cmp = a.CompareTo(b);
                    return cmp;
                });

                for (int i = 0; i < count; i++)
                {
                    int led = order[i];
                    layout.RowOfLed[led] = row;
                    layout.ColumnOfLed[led] = RowColumns[row][i];
                    layout.UsageOfLed[led] = RowUsages[row][i];
                    if (RowUsages[row][i] != 0)
                        layout._usageToLed[RowUsages[row][i]] = led;
                }

                start += count;
            }

            return layout;
        }

        public int FindLedByUsage(byte usage)
        {
            int led;
            if (_usageToLed.TryGetValue(usage, out led))
                return led;
            return -1;
        }
    }
}
