using System;
using EspKeyboardStudio;

namespace EspKeyboardStudioTools
{
    internal static class ColumnGridProbe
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
                    Console.WriteLine("Lamps=" + layout.LedCount + " rows=" + KeyboardLayout.RowCount + " cols=" + KeyboardLayout.ColumnCount);
                    for (int c = 0; c < KeyboardLayout.ColumnCount; c++)
                    {
                        System.Collections.Generic.SortedSet<int> rows = new System.Collections.Generic.SortedSet<int>();
                        int count = 0;
                        for (int i = 0; i < layout.LedCount; i++)
                        {
                            if (layout.ColumnOfLed[i] != c) continue;
                            rows.Add(layout.RowOfLed[i]);
                            count++;
                        }
                        Console.Write("col " + c.ToString("00") + ": rows=" + string.Join(",", rows) + " count=" + count);
                        if (rows.Count > 0)
                        {
                            int bottom = 0;
                            foreach (int r in rows) if (r > bottom) bottom = r;
                            Console.Write(" bottom=" + bottom);
                        }
                        Console.WriteLine();
                    }
                    Console.WriteLine("--- grid of present keys ---");
                    for (int r = 0; r < KeyboardLayout.RowCount; r++)
                    {
                        Console.Write("row " + r + ": ");
                        for (int c = 0; c < KeyboardLayout.ColumnCount; c++)
                        {
                            bool found = false;
                            for (int i = 0; i < layout.LedCount; i++)
                            {
                                if (layout.RowOfLed[i] == r && layout.ColumnOfLed[i] == c) { found = true; break; }
                            }
                            Console.Write(found ? "X" : ".");
                        }
                        Console.WriteLine();
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}
