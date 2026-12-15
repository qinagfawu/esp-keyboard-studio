using System;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 把单声道音频转成 32 个对数频段的 0..1 能量，并附带低音/整体能量/节拍脉冲。
    /// Process 从音频线程调用，Snapshot 从渲染线程调用，内部用锁保护。
    /// </summary>
    public sealed class SpectrumAnalyzer
    {
        public const int BandCount = 32;
        public const int FftSize = 2048;
        public const int HopSize = 512;

        private readonly object _sync = new object();
        private readonly float[] _ring = new float[FftSize];
        private int _writePos;
        private int _sinceHop;
        private int _samplesSeen;

        private readonly float[] _window = new float[FftSize];
        private readonly float[] _fftRe = new float[FftSize];
        private readonly float[] _fftIm = new float[FftSize];
        private readonly int[] _bandFirstBin = new int[BandCount];
        private readonly int[] _bandLastBin = new int[BandCount];

        private readonly float[] _display = new float[BandCount];
        private float _bass;
        private float _overall;
        private float _beat;
        private float _beatAverage;
        private int _beatCooldown;

        private int _sampleRate = 48000;
        private float _gain = 3f;
        private float _decay = 0.92f;

        public SpectrumAnalyzer()
        {
            Configure(48000);
        }

        public void Configure(int sampleRate)
        {
            if (sampleRate < 8000) sampleRate = 8000;
            lock (_sync)
            {
                _sampleRate = sampleRate;
                for (int i = 0; i < FftSize; i++)
                    _window[i] = 0.5f * (1f - (float)Math.Cos(2.0 * Math.PI * i / (FftSize - 1)));

                double fMin = 40.0;
                double fMax = Math.Min(16000.0, sampleRate / 2.0 - 200.0);
                if (fMax <= fMin * 2) fMax = sampleRate / 2.0 - 200.0;
                double binHz = (double)sampleRate / FftSize;

                for (int band = 0; band < BandCount; band++)
                {
                    double t0 = (double)band / BandCount;
                    double t1 = (double)(band + 1) / BandCount;
                    double f0 = fMin * Math.Pow(fMax / fMin, t0);
                    double f1 = fMin * Math.Pow(fMax / fMin, t1);

                    int first = (int)Math.Floor(f0 / binHz);
                    int last = (int)Math.Ceiling(f1 / binHz);
                    if (first < 1) first = 1;
                    if (last > FftSize / 2 - 1) last = FftSize / 2 - 1;
                    if (last < first) last = first;
                    _bandFirstBin[band] = first;
                    _bandLastBin[band] = last;
                }
            }
        }

        public void SetParameters(float gain, float decay)
        {
            if (gain < 0.05f) gain = 0.05f;
            if (gain > 10f) gain = 10f;
            if (decay < 0.3f) decay = 0.3f;
            if (decay > 0.995f) decay = 0.995f;
            lock (_sync)
            {
                _gain = gain;
                _decay = decay;
            }
        }

        public void Process(float[] samples, int count)
        {
            if (samples == null || count <= 0) return;
            if (count > samples.Length) count = samples.Length;

            lock (_sync)
            {
                for (int i = 0; i < count; i++)
                {
                    float s = samples[i];
                    if (float.IsNaN(s) || float.IsInfinity(s)) s = 0f;
                    _ring[_writePos] = s;
                    _writePos++;
                    if (_writePos >= FftSize) _writePos = 0;
                    _sinceHop++;
                    _samplesSeen++;

                    if (_sinceHop >= HopSize)
                    {
                        _sinceHop -= HopSize;
                        if (_samplesSeen >= FftSize)
                            ComputeSpectrum();
                    }
                }
            }
        }

        private void ComputeSpectrum()
        {
            int idx = _writePos;
            for (int i = 0; i < FftSize; i++)
            {
                _fftRe[i] = _ring[idx] * _window[i];
                _fftIm[i] = 0f;
                idx++;
                if (idx >= FftSize) idx = 0;
            }

            Fft(_fftRe, _fftIm);

            float bassSum = 0f;
            float overallSum = 0f;

            for (int band = 0; band < BandCount; band++)
            {
                int first = _bandFirstBin[band];
                int last = _bandLastBin[band];
                double maxMagnitude = 0.0;
                for (int bin = first; bin <= last; bin++)
                {
                    float re = _fftRe[bin];
                    float im = _fftIm[bin];
                    double magnitude = Math.Sqrt((double)re * re + (double)im * im);
                    if (magnitude > maxMagnitude)
                        maxMagnitude = magnitude;
                }

                // 每个频段取峰值 bin。满幅正弦在 Hann 窗下单 bin 幅度约 N/4；
                // 再除以 N/8 可以让安静一些的频段也有可见的显示高度。
                double raw = maxMagnitude / (FftSize / 8.0) * _gain;
                double level = Math.Log10(1.0 + raw * 20.0) / Math.Log10(21.0);
                if (level < 0.0) level = 0.0;
                if (level > 1.0) level = 1.0;

                float shown = (float)level;
                float decayed = _display[band] * _decay;
                _display[band] = shown > decayed ? shown : decayed;

                overallSum += _display[band];
                if (band <= 3)
                    bassSum += _display[band];
            }

            float bass = bassSum / 4f;
            float overall = overallSum / BandCount;

            _beat *= 0.90f;
            if (_beatCooldown > 0) _beatCooldown--;
            _beatAverage = _beatAverage * 0.985f + bass * 0.015f;
            if (_beatCooldown == 0 && bass > _beatAverage * 1.35f + 0.08f && bass > 0.20f)
            {
                _beat = 1f;
                _beatCooldown = 6;
            }

            _bass = bass;
            _overall = overall;
        }

        public void Snapshot(float[] bands, out float bass, out float overall, out float beat)
        {
            lock (_sync)
            {
                if (bands != null)
                    Array.Copy(_display, bands, Math.Min(bands.Length, BandCount));
                bass = _bass;
                overall = _overall;
                beat = _beat;
            }
        }

        private static void Fft(float[] re, float[] im)
        {
            int n = re.Length;
            int j = 0;
            for (int i = 0; i < n; i++)
            {
                if (i < j)
                {
                    float tr = re[i]; re[i] = re[j]; re[j] = tr;
                    float ti = im[i]; im[i] = im[j]; im[j] = ti;
                }
                int m = n >> 1;
                while (j >= m && m > 0)
                {
                    j -= m;
                    m >>= 1;
                }
                j += m;
            }

            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = -2.0 * Math.PI / len;
                float wRe = (float)Math.Cos(angle);
                float wIm = (float)Math.Sin(angle);
                for (int start = 0; start < n; start += len)
                {
                    float curRe = 1f;
                    float curIm = 0f;
                    int half = len >> 1;
                    for (int k = 0; k < half; k++)
                    {
                        int u = start + k;
                        int v = u + half;
                        float tr = curRe * re[v] - curIm * im[v];
                        float ti = curRe * im[v] + curIm * re[v];
                        re[v] = re[u] - tr;
                        im[v] = im[u] - ti;
                        re[u] = re[u] + tr;
                        im[u] = im[u] + ti;

                        float nextRe = curRe * wRe - curIm * wIm;
                        curIm = curRe * wIm + curIm * wRe;
                        curRe = nextRe;
                    }
                }
            }
        }
    }
}
