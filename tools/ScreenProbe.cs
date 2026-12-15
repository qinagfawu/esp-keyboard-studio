using System;
using EspKeyboardStudio;

namespace EspKeyboardStudioTools
{
    internal static class ScreenProbe
    {
        private static int Main()
        {
            try
            {
                using (ScreenSampler sampler = new ScreenSampler())
                {
                    Console.WriteLine("Update1=" + sampler.Update());
                    Console.WriteLine("Error=" + (sampler.LastError ?? string.Empty));
                    RgbColor avg = sampler.AverageColor;
                    Console.WriteLine("Average=" + avg.R + "," + avg.G + "," + avg.B);
                    RgbColor c1 = sampler.GetColorAt(0.5, 0.5);
                    RgbColor c2 = sampler.GetColorAt(0.25, 0.25);
                    RgbColor c3 = sampler.GetColorAt(0.75, 0.75);
                    Console.WriteLine("Center=" + c1.R + "," + c1.G + "," + c1.B);
                    Console.WriteLine("Quarter=" + c2.R + "," + c2.G + "," + c2.B);
                    Console.WriteLine("ThreeQuarter=" + c3.R + "," + c3.G + "," + c3.B);
                    System.Threading.Thread.Sleep(250);
                    Console.WriteLine("Update2=" + sampler.Update());
                    avg = sampler.AverageColor;
                    Console.WriteLine("Average2=" + avg.R + "," + avg.G + "," + avg.B);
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
