using System;
using EspKeyboardStudio;

namespace EspKeyboardStudioTools
{
    internal static class LayoutProbe
    {
        private static int Main()
        {
            try
            {
                using (WinRtLampArray lamp = new WinRtLampArray())
                {
                    if (!lamp.Connect())
                    {
                        Console.WriteLine("Connect failed: " + lamp.LastError);
                        return 1;
                    }
                    KeyboardLayout layout = KeyboardLayout.Build(lamp);
                    Console.WriteLine("Lamps=" + layout.LedCount);
                    byte[] usages = new byte[]
                    {
                        0x29, 0x3A, 0x04, 0x16, 0x2C, 0xE1, 0x52, 0x4C, 0x4A, 0x4B, 0x50, 0x4F
                    };
                    string[] names = new string[]
                    {
                        "Esc", "F1", "A", "S", "Space", "LShift", "Up", "Del", "Home", "PgUp", "Left", "Right"
                    };
                    for (int i = 0; i < usages.Length; i++)
                    {
                        int led = layout.FindLedByUsage(usages[i]);
                        if (led < 0)
                            Console.WriteLine(names[i] + " -> missing");
                        else
                            Console.WriteLine(names[i] + " -> led=" + led + " row=" + layout.RowOfLed[led] +
                                " col=" + layout.ColumnOfLed[led] + " x=" + layout.Lamps[led].XNorm.ToString("0.000"));
                    }
                    // Row counts sanity check.
                    int[] counts = new int[KeyboardLayout.RowCount];
                    for (int i = 0; i < layout.LedCount; i++) counts[layout.RowOfLed[i]]++;
                    Console.WriteLine("Row counts=" + string.Join(",", counts));
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.ToString());
                return 1;
            }
        }
    }
}
