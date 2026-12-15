using System;
using EspKeyboardStudio;

namespace EspKeyboardStudioTools
{
    internal static class MinUpdateProbe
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
                    Console.WriteLine("Device=" + lamp.DeviceName);
                    Console.WriteLine("Lamps=" + lamp.LampCount);
                    Console.WriteLine("IsAvailable=" + lamp.IsAvailable);
                    Console.WriteLine("MinUpdateIntervalMs=" + lamp.MinUpdateIntervalMs.ToString("0.###"));
                    if (lamp.MinUpdateIntervalMs > 0)
                        Console.WriteLine("DeviceMaxFps=" + (1000.0 / lamp.MinUpdateIntervalMs).ToString("0.##"));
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
