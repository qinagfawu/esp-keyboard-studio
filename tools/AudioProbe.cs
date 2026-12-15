using System;
using System.IO;
using System.Media;
using System.Threading;
using EspKeyboardStudio;

namespace EspKeyboardStudioTools
{
    internal static class AudioProbe
    {
        private static int Main(string[] args)
        {
            SpectrumAnalyzer analyzer = new SpectrumAnalyzer();
            WasapiLoopback loopback = new WasapiLoopback();
            loopback.SamplesAvailable += analyzer.Process;

            try
            {
                loopback.Start();
                analyzer.Configure(loopback.SampleRate);
                Console.WriteLine("Audio format: " + loopback.FormatDescription);
                Thread.Sleep(300);

                Console.WriteLine("Playing a 440 Hz test tone for 1.2 s...");
                byte[] wav = BuildToneWav(440.0, 0.05, 1200, 44100);
                using (MemoryStream ms = new MemoryStream(wav))
                using (SoundPlayer player = new SoundPlayer(ms))
                {
                    player.Play();
                    for (int step = 0; step < 10; step++)
                    {
                        Thread.Sleep(150);
                        Dump(analyzer, step);
                    }
                    player.Stop();
                }

                Console.WriteLine("After tone:");
                for (int step = 0; step < 5; step++)
                {
                    Thread.Sleep(150);
                    Dump(analyzer, 10 + step);
                }

                loopback.Stop();
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.ToString());
                try { loopback.Stop(); } catch { }
                return 1;
            }
        }

        private static void Dump(SpectrumAnalyzer analyzer, int step)
        {
            float[] bands = new float[SpectrumAnalyzer.BandCount];
            float bass, overall, beat;
            analyzer.Snapshot(bands, out bass, out overall, out beat);

            int best = 0;
            float bestValue = 0f;
            for (int i = 0; i < bands.Length; i++)
            {
                if (bands[i] > bestValue) { bestValue = bands[i]; best = i; }
            }

            Console.WriteLine("t={0:0.00}s  bass={1:0.00} overall={2:0.00} beat={3:0.00} bestBand={4} ({5:0.00})  bands[8..16]={6}",
                step * 0.15, bass, overall, beat, best, bestValue,
                string.Join(" ", FormatBands(bands, 8, 16)));
        }

        private static string[] FormatBands(float[] bands, int from, int to)
        {
            string[] result = new string[Math.Max(0, to - from + 1)];
            for (int i = from; i <= to && i < bands.Length; i++)
                result[i - from] = bands[i].ToString("0.0");
            return result;
        }

        private static byte[] BuildToneWav(double frequency, double amplitude, int durationMs, int sampleRate)
        {
            int samples = (int)((long)sampleRate * durationMs / 1000);
            int dataBytes = samples * 2;
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);
                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / sampleRate;
                    // 两端加 20ms 淡入淡出，避免爆音。
                    double env = 1.0;
                    int fade = sampleRate / 50;
                    if (i < fade) env = (double)i / fade;
                    else if (i > samples - fade) env = (double)(samples - i) / fade;
                    double v = Math.Sin(2.0 * Math.PI * frequency * t) * amplitude * env;
                    bw.Write((short)(v * 32767.0));
                }
                bw.Flush();
                return ms.ToArray();
            }
        }
    }
}
