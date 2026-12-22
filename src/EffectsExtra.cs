using System;
using System.Collections.Generic;
using System.Globalization;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 扩展光效集合。全部基于 EffectContext 的现有数据计算，
    /// 不改变渲染帧率(60fps)与键盘写入上限(30Hz)。
    /// </summary>
    internal static class EffectMath
    {
        public static float Frac(float v)
        {
            return v - (float)Math.Floor(v);
        }

        public static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static float Smooth(float v)
        {
            v = Clamp(v, 0f, 1f);
            return v * v * (3f - 2f * v);
        }

        public static float Bell(float x, float width)
        {
            return (float)Math.Exp(-(x * x) / (width * width));
        }

        public static float Hash(int n)
        {
            uint x = (uint)n;
            x = (x ^ 61u) ^ (x >> 16);
            x *= 9u;
            x = x ^ (x >> 4);
            x *= 0x27d4eb2du;
            x = x ^ (x >> 15);
            return (x & 0xffffu) / 65535f;
        }

        public static float EffCol(EffectContext ctx, int col)
        {
            return ctx.Flip ? (KeyboardLayout.ColumnCount - 1 - col) : col;
        }

        public static float XNorm(EffectContext ctx, LampPosition pos)
        {
            return ctx.Flip ? 1f - (float)pos.XNorm : (float)pos.XNorm;
        }
    }

    public sealed class HorizontalWaveEffect : EffectBase
    {
        public override string Id { get { return "horizontal_wave"; } }
        public override string DisplayName { get { return "横向流光"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.28f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float phase = x - t;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(phase));
                float peak = EffectMath.Bell(EffectMath.Frac(phase) - 0.5f, 0.22f);
                colors[i] = c.Scale(0.14f + 0.86f * peak);
            }
        }
    }

    public sealed class VerticalWaveEffect : EffectBase
    {
        public override string Id { get { return "vertical_wave"; } }
        public override string DisplayName { get { return "纵向波浪"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.24f;
            for (int i = 0; i < colors.Length; i++)
            {
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float phase = y - t;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(phase));
                float peak = 0.5f + 0.5f * (float)Math.Sin(2f * (float)Math.PI * phase);
                colors[i] = c.Scale(0.12f + 0.88f * peak);
            }
        }
    }

    public sealed class DiagonalWaveEffect : EffectBase
    {
        public override string Id { get { return "diagonal_wave"; } }
        public override string DisplayName { get { return "斜向波浪"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.26f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float phase = x * 0.85f + y * 0.55f - t;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(phase));
                float peak = 0.5f + 0.5f * (float)Math.Sin(2f * (float)Math.PI * phase);
                colors[i] = c.Scale(0.10f + 0.90f * peak * peak);
            }
        }
    }

    public sealed class RadialWaveEffect : EffectBase
    {
        public override string Id { get { return "radial_wave"; } }
        public override string DisplayName { get { return "中心扩散波"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.35f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * 2.2f;
                float dy = (y - 0.5f) * 1.6f;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float phase = dist - t;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(dist * 0.7f + t * 0.2f));
                float ring = EffectMath.Bell(EffectMath.Frac(phase) - 0.5f, 0.18f);
                colors[i] = c.Scale(0.08f + 0.92f * ring);
            }
        }
    }

    public sealed class ConvergeWaveEffect : EffectBase
    {
        public override string Id { get { return "converge_wave"; } }
        public override string DisplayName { get { return "双波汇聚"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = EffectMath.Frac(ctx.AnimationTime * 0.22f);
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dLeft = EffectMath.Bell(x - t, 0.11f);
                float dRight = EffectMath.Bell(x - (1f - t), 0.11f);
                float amount = Math.Max(dLeft, dRight);
                float meet = dLeft * dRight * 4f;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(x * 0.6f + t));
                c = RgbColor.Lerp(c, RgbColor.White, EffectMath.Clamp(meet, 0f, 0.6f));
                colors[i] = c.Scale(0.06f + 0.94f * amount + 0.25f * meet);
            }
        }
    }

    public sealed class RiverEffect : EffectBase
    {
        public override string Id { get { return "river"; } }
        public override string DisplayName { get { return "流光河"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float v = (float)Math.Sin(x * 5.2f + t * 0.9f)
                        + (float)Math.Sin(y * 4.1f - t * 0.7f)
                        + (float)Math.Sin((x + y) * 3.7f + t * 0.5f);
                v = v / 3f * 0.5f + 0.5f;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(v * 0.85f + t * 0.05f));
                colors[i] = c.Scale(0.15f + 0.85f * EffectMath.Smooth(v));
            }
        }
    }

    public sealed class AudioPulseEffect : EffectBase
    {
        public override string Id { get { return "audio_pulse"; } }
        public override string DisplayName { get { return "音量脉冲"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float energy = EffectMath.Clamp(ctx.Overall * 1.35f, 0f, 1f);
            RgbColor c = ctx.Theme.Get(EffectMath.Frac(ctx.AnimationTime * 0.08f));
            c = RgbColor.Lerp(c, RgbColor.White, ctx.Beat * 0.45f);
            float amount = 0.10f + 0.90f * energy;
            for (int i = 0; i < colors.Length; i++)
                colors[i] = c.Scale(amount);
        }
    }

    public sealed class AudioRippleEffect : EffectBase
    {
        private float _lastBeat;
        private float _beatAge = 10f;
        private float _beatStrength;

        public override string Id { get { return "audio_ripple"; } }
        public override string DisplayName { get { return "节拍涟漪"; } }

        public override void Reset()
        {
            _lastBeat = 0f;
            _beatAge = 10f;
            _beatStrength = 0f;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            if (ctx.Beat > 0.45f && ctx.Beat > _lastBeat)
            {
                _beatAge = 0f;
                _beatStrength = Math.Max(ctx.Bass, ctx.Beat);
            }
            _lastBeat = ctx.Beat;
            _beatAge += ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);

            KeyboardLayout layout = ctx.Layout;
            float radius = _beatAge * 7f;
            float fade = EffectMath.Clamp(1f - _beatAge / 1.8f, 0f, 1f);
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * (KeyboardLayout.ColumnCount - 1);
                float dy = (y - 0.5f) * (KeyboardLayout.RowCount - 1) * 0.9f;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float ring = EffectMath.Bell(dist - radius, 1.1f) * fade;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(dist * 0.06f + ctx.AnimationTime * 0.08f));
                float baseGlow = 0.03f + ctx.Bass * 0.12f;
                colors[i] = c.Scale(baseGlow + ring * (0.35f + _beatStrength * 0.65f));
            }
        }
    }

    public sealed class AudioWaveEffect : EffectBase
    {
        public override string Id { get { return "audio_wave"; } }
        public override string DisplayName { get { return "对称声波"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            int half = bands.Length / 2;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                int effCol = (int)EffectMath.EffCol(ctx, col);
                int b = effCol < half ? (half - 1 - effCol) : (effCol - half);
                if (b < 0 || b >= half) b = 0;
                float level = EffectMath.Clamp(bands[b] * 1.3f, 0f, 1f);
                float centerRow = (KeyboardLayout.RowCount - 1) / 2f;
                float distFromCenter = Math.Abs(row - centerRow) / centerRow;
                float amount = EffectMath.Clamp(level * 1.4f - distFromCenter * 0.9f, 0f, 1f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(effCol / 15f + ctx.AnimationTime * 0.06f));
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class AudioBeatHueEffect : EffectBase
    {
        private float _hue;
        private float _lastBeat;

        public override string Id { get { return "audio_beat_hue"; } }
        public override string DisplayName { get { return "节拍变色"; } }

        public override void Reset()
        {
            _hue = 0f;
            _lastBeat = 0f;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            if (ctx.Beat > 0.5f && ctx.Beat > _lastBeat)
                _hue = EffectMath.Frac(_hue + 0.13f + ctx.Bass * 0.07f);
            _lastBeat = ctx.Beat;

            float level = 0.14f + 0.86f * EffectMath.Clamp(ctx.Overall * 1.25f, 0f, 1f);
            for (int i = 0; i < colors.Length; i++)
            {
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(_hue + ctx.AnimationTime * 0.02f));
                colors[i] = c.Scale(level);
            }
        }
    }

    public sealed class AudioVuEffect : EffectBase
    {
        public override string Id { get { return "audio_vu"; } }
        public override string DisplayName { get { return "双声道电平"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            int half = bands.Length / 2;
            float left = 0f, right = 0f;
            for (int b = 0; b < half; b++) left += bands[b];
            for (int b = half; b < bands.Length; b++) right += bands[b];
            left = EffectMath.Clamp(left / half * 1.8f, 0f, 1f);
            right = EffectMath.Clamp(right / half * 1.8f, 0f, 1f);

            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                int effCol = (int)EffectMath.EffCol(ctx, col);
                bool isRight = effCol >= 7;
                float level = isRight ? right : left;
                float rowFromBottom = (KeyboardLayout.RowCount - 1 - row) / (float)(KeyboardLayout.RowCount - 1);
                float lit = EffectMath.Clamp(level * 1.25f - rowFromBottom, 0f, 1f) * 6f;
                lit = EffectMath.Clamp(lit, 0f, 1f);
                RgbColor c = rowFromBottom > 0.8f
                    ? new RgbColor(255, 60, 40)
                    : (rowFromBottom > 0.6f ? new RgbColor(255, 200, 30) : ctx.Theme.Get(isRight ? 0.7f : 0.2f));
                colors[i] = c.Scale(0.03f + 0.97f * lit);
            }
        }
    }

    public sealed class AudioSpectrumCenterEffect : EffectBase
    {
        private const int Columns = 15;
        private readonly float[] _levels = new float[Columns];

        public override string Id { get { return "audio_spectrum_center"; } }
        public override string DisplayName { get { return "中心频谱"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            for (int c = 0; c < Columns; c++)
            {
                float norm = Math.Abs(c - 7f) / 7f;
                int b = (int)(norm * (bands.Length - 1));
                float max = 0f;
                for (int k = Math.Max(0, b - 2); k <= Math.Min(bands.Length - 1, b + 2); k++)
                    if (bands[k] > max) max = bands[k];
                _levels[c] = max;
            }
            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                int effCol = (int)EffectMath.EffCol(ctx, col);
                float level = _levels[effCol];
                float rowFromBottom = (KeyboardLayout.RowCount - 1 - row) / (float)(KeyboardLayout.RowCount - 1);
                float lit = EffectMath.Clamp(level * 1.3f * (KeyboardLayout.RowCount - 1) - rowFromBottom * (KeyboardLayout.RowCount - 1), 0f, 1f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(effCol / 15f + ctx.AnimationTime * 0.05f));
                colors[i] = c.Scale(0.025f + 0.975f * lit);
            }
        }
    }

    public sealed class KeySparkEffect : EffectBase
    {
        private sealed class Spark
        {
            public float Start;
            public float X;
            public int Row;
            public byte Usage;
            public float Fade;
        }

        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<Spark> _sparks = new List<Spark>();
        private readonly List<byte> _newUsages = new List<byte>();
        private float _localTime;
        private const int MaxSparks = 16;

        public override string Id { get { return "key_spark"; } }
        public override string DisplayName { get { return "按键火花"; } }

        public override void Reset()
        {
            _sparks.Clear();
            _localTime = 0f;
            _watcher.Reset();
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _localTime += ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);
            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            for (int i = 0; i < _newUsages.Count; i++)
            {
                int led = layout.FindLedByUsage(_newUsages[i]);
                if (led < 0) continue;
                Spark s = new Spark();
                s.Start = _localTime;
                s.Usage = _newUsages[i];
                s.X = (float)layout.Lamps[led].XNorm;
                s.Row = layout.RowOfLed[led];
                s.Fade = 0.75f;
                _sparks.Add(s);
                if (_sparks.Count > MaxSparks) _sparks.RemoveAt(0);
            }
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                if (!GlobalKeyPoller.IsUsageHeld(_sparks[i].Usage) && _localTime - _sparks[i].Start > 0.25f)
                {
                    _sparks[i].Fade = Math.Min(_sparks[i].Fade, _localTime - _sparks[i].Start + 0.12f);
                }
                if (_localTime - _sparks[i].Start > _sparks[i].Fade)
                    _sparks.RemoveAt(i);
            }

            for (int i = 0; i < colors.Length; i++)
            {
                float x = (float)layout.Lamps[i].XNorm;
                int row = layout.RowOfLed[i];
                float best = 0f;
                RgbColor bestColor = RgbColor.Black;
                for (int s = 0; s < _sparks.Count; s++)
                {
                    Spark sp = _sparks[s];
                    float age = _localTime - sp.Start;
                    float fade = EffectMath.Clamp(1f - age / sp.Fade, 0f, 1f);
                    float dx = (x - sp.X) * (KeyboardLayout.ColumnCount - 1);
                    float dy = row - sp.Row;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float amount = EffectMath.Bell(dist, 0.7f + age * 1.3f) * fade;
                    if (amount > best)
                    {
                        best = amount;
                        bestColor = ctx.Theme.Get(sp.X);
                    }
                }
                colors[i] = bestColor.Scale(0.015f + best * 0.985f);
            }
        }
    }

    public sealed class KeyColumnEffect : EffectBase
    {
        private sealed class ColumnFlash
        {
            public float Start;
            public int Col;
            public byte Usage;
        }

        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<ColumnFlash> _flashes = new List<ColumnFlash>();
        private readonly List<byte> _newUsages = new List<byte>();
        private float _localTime;

        public override string Id { get { return "key_column"; } }
        public override string DisplayName { get { return "按键光柱"; } }

        public override void Reset()
        {
            _flashes.Clear();
            _localTime = 0f;
            _watcher.Reset();
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _localTime += ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);
            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            for (int i = 0; i < _newUsages.Count; i++)
            {
                int led = layout.FindLedByUsage(_newUsages[i]);
                if (led < 0) continue;
                ColumnFlash f = new ColumnFlash();
                f.Start = _localTime;
                f.Col = layout.ColumnOfLed[led];
                f.Usage = _newUsages[i];
                _flashes.Add(f);
                if (_flashes.Count > 12) _flashes.RemoveAt(0);
            }
            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                float age = _localTime - _flashes[i].Start;
                float maxAge = GlobalKeyPoller.IsUsageHeld(_flashes[i].Usage) ? 1.2f : 0.45f;
                if (age > maxAge) _flashes.RemoveAt(i);
            }

            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                float best = 0f;
                RgbColor bestColor = RgbColor.Black;
                for (int f = 0; f < _flashes.Count; f++)
                {
                    ColumnFlash fl = _flashes[f];
                    if (fl.Col != col) continue;
                    float age = _localTime - fl.Start;
                    float maxAge = GlobalKeyPoller.IsUsageHeld(fl.Usage) ? 1.2f : 0.45f;
                    float fade = EffectMath.Clamp(1f - age / maxAge, 0f, 1f);
                    float wave = EffectMath.Bell(row - age * 6f, 1.4f);
                    float amount = (0.35f + 0.65f * wave) * fade;
                    if (amount > best)
                    {
                        best = amount;
                        bestColor = ctx.Theme.Get(fl.Col / 15f);
                    }
                }
                colors[i] = bestColor.Scale(0.015f + best * 0.985f);
            }
        }
    }

    public sealed class KeyHeatmapEffect : EffectBase
    {
        private readonly float[] _heat = new float[KeyboardLayout.ExpectedLampCount];
        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<byte> _newUsages = new List<byte>();

        public override string Id { get { return "key_heatmap"; } }
        public override string DisplayName { get { return "按键热力图"; } }

        public override void Reset()
        {
            Array.Clear(_heat, 0, _heat.Length);
            _watcher.Reset();
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            for (int i = 0; i < _newUsages.Count; i++)
            {
                int led = layout.FindLedByUsage(_newUsages[i]);
                if (led >= 0 && led < _heat.Length) _heat[led] = 1f;
            }
            float cool = EffectMath.Clamp(ctx.DeltaTime * 0.35f, 0f, 1f);
            for (int i = 0; i < colors.Length && i < _heat.Length; i++)
            {
                if (GlobalKeyPoller.IsUsageHeld(layout.UsageOfLed[i]))
                    _heat[i] = 1f;
                else
                    _heat[i] = Math.Max(0f, _heat[i] - cool);
                float h = _heat[i];
                RgbColor c = ctx.Theme.Get(h);
                c = RgbColor.Lerp(c, RgbColor.White, h * h * 0.5f);
                colors[i] = c.Scale(0.02f + 0.98f * h);
            }
        }
    }

    public sealed class FireEffect : EffectBase
    {
        public override string Id { get { return "fire"; } }
        public override string DisplayName { get { return "烈焰"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float turbulence = (float)Math.Sin(x * 9f + t * 2.1f) * 0.12f
                                 + (float)Math.Sin(x * 17f - t * 3.3f) * 0.07f
                                 + (float)Math.Sin(y * 6f + t * 1.4f) * 0.05f;
                float heat = EffectMath.Clamp((1f - y) * 1.15f + turbulence, 0f, 1f);
                RgbColor c = ctx.Theme.IsRainbow
                    ? RgbColor.FromHsv(8f + heat * 42f, 1f, 1f)
                    : RgbColor.Lerp(new RgbColor(180, 12, 0), ctx.Theme.Get(heat), heat);
                colors[i] = c.Scale(0.08f + 0.92f * heat * heat);
            }
        }
    }

    public sealed class AuroraEffect : EffectBase
    {
        public override string Id { get { return "aurora"; } }
        public override string DisplayName { get { return "极光"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.45f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float band1 = (float)Math.Sin(x * 3.2f + t) * 0.16f + 0.42f;
                float band2 = (float)Math.Sin(x * 5.1f - t * 0.7f) * 0.12f + 0.72f;
                float a1 = EffectMath.Bell(y - band1, 0.16f);
                float a2 = EffectMath.Bell(y - band2, 0.12f);
                float amount = EffectMath.Clamp(a1 + a2 * 0.8f, 0f, 1f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(x * 0.4f + y * 0.3f + t * 0.06f));
                colors[i] = c.Scale(0.03f + 0.97f * amount);
            }
        }
    }

    public sealed class PlasmaEffect : EffectBase
    {
        public override string Id { get { return "plasma"; } }
        public override string DisplayName { get { return "等离子"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.7f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float v = (float)Math.Sin(x * 6f + t)
                        + (float)Math.Sin(y * 5f - t * 0.8f)
                        + (float)Math.Sin((x + y) * 4f + t * 0.6f)
                        + (float)Math.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f)) * 6f;
                v = v / 4f * 0.5f + 0.5f;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(v + t * 0.04f));
                colors[i] = c.Scale(0.10f + 0.90f * EffectMath.Smooth(v));
            }
        }
    }

    public sealed class MatrixRainEffect : EffectBase
    {
        private readonly float[] _heads = new float[KeyboardLayout.ColumnCount];
        private readonly float[] _speeds = new float[KeyboardLayout.ColumnCount];
        private bool _initialized;

        public override string Id { get { return "matrix_rain"; } }
        public override string DisplayName { get { return "数字雨"; } }

        public override void Reset()
        {
            _initialized = false;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            if (!_initialized)
            {
                for (int c = 0; c < KeyboardLayout.ColumnCount; c++)
                {
                    _heads[c] = EffectMath.Hash(c * 31 + 7) * 12f - 3f;
                    _speeds[c] = 1.6f + EffectMath.Hash(c * 17 + 3) * 2.4f;
                }
                _initialized = true;
            }
            KeyboardLayout layout = ctx.Layout;
            float dt = ctx.DeltaTime * Math.Min(ctx.Speed, 1.6f);
            for (int c = 0; c < KeyboardLayout.ColumnCount; c++)
            {
                _heads[c] += dt * _speeds[c];
                if (_heads[c] > KeyboardLayout.RowCount + 7f)
                {
                    _heads[c] = -7f;
                    _speeds[c] = 1.6f + EffectMath.Hash((int)(ctx.Time * 100f) + c * 13) * 2.4f;
                }
            }
            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int effCol = (int)EffectMath.EffCol(ctx, col);
                int row = layout.RowOfLed[i];
                float behind = _heads[effCol] - row;
                float amount = behind >= 0f && behind < 4f
                    ? (behind < 0.6f ? 1f : EffectMath.Clamp(1f - (behind - 0.6f) / 3.4f, 0f, 1f))
                    : 0f;
                RgbColor c = behind < 0.6f ? new RgbColor(220, 255, 220) : ctx.Theme.Get(0.35f);
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class StarfieldEffect : EffectBase
    {
        public override string Id { get { return "starfield"; } }
        public override string DisplayName { get { return "星空闪烁"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime;
            for (int i = 0; i < colors.Length; i++)
            {
                float seed = EffectMath.Hash(i * 37 + 11);
                float phase = t * (0.6f + seed * 1.8f) + seed * 20f;
                float twinkle = 0.5f + 0.5f * (float)Math.Sin(phase);
                float bright = EffectMath.Smooth(twinkle) * (0.25f + 0.75f * EffectMath.Hash(i * 13 + 5));
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(seed * 0.8f + t * 0.02f));
                colors[i] = c.Scale(0.02f + 0.98f * bright);
            }
        }
    }

    public sealed class ShootingStarEffect : EffectBase
    {
        private float _timer;
        private float _startX;
        private float _startY;
        private float _dirX;
        private float _dirY;

        public override string Id { get { return "shooting_star"; } }
        public override string DisplayName { get { return "流星"; } }

        public override void Reset()
        {
            _timer = 0f;
            _startX = -10f;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float dt = ctx.DeltaTime * Math.Min(ctx.Speed, 1.6f);
            _timer += dt;
            if (_timer > 2.4f)
            {
                _timer = 0f;
                int seed = (int)(ctx.Time * 1000f);
                _startX = -2f + EffectMath.Hash(seed + 1) * 2f;
                _startY = EffectMath.Hash(seed + 2) * 4f;
                _dirX = 9f + EffectMath.Hash(seed + 3) * 6f;
                _dirY = 1.5f + EffectMath.Hash(seed + 4) * 3f;
            }
            float headX = _startX + _timer * _dirX;
            float headY = _startY + _timer * _dirY;
            float len = (float)Math.Sqrt(_dirX * _dirX + _dirY * _dirY);
            float ux = _dirX / len;
            float uy = _dirY / len;

            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]) * 14f;
                float y = layout.RowOfLed[i];
                float dx = x - headX;
                float dy = y - headY;
                float along = dx * ux + dy * uy;
                float perp = -dx * uy + dy * ux;
                float tail = along >= -4.5f && along <= 0.4f && _timer < 1.6f
                    ? EffectMath.Bell(perp, 0.55f) * EffectMath.Clamp((along + 4.5f) / 4.9f, 0f, 1f)
                    : 0f;
                float sparkle = EffectMath.Hash(i * 29 + 3) > 0.97f ? 0.12f : 0f;
                RgbColor c = tail > 0.3f ? RgbColor.White : ctx.Theme.Get(0.6f);
                colors[i] = c.Scale(0.015f + sparkle + tail);
            }
        }
    }

    public sealed class CheckerEffect : EffectBase
    {
        public override string Id { get { return "checker"; } }
        public override string DisplayName { get { return "棋盘格"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            bool flip = ((int)(ctx.AnimationTime * 2.2f) % 2) == 0;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                bool on = (((col + row) % 2) == 0) ^ flip;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(ctx.AnimationTime * 0.06f));
                colors[i] = c.Scale(on ? 1f : 0.04f);
            }
        }
    }

    public sealed class ScanlineEffect : EffectBase
    {
        public override string Id { get { return "scanline"; } }
        public override string DisplayName { get { return "激光扫描"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = EffectMath.Frac(ctx.AnimationTime * 0.25f);
            float pos = t < 0.5f ? t * 2f : (1f - t) * 2f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float d = Math.Abs(x - pos);
                float line = EffectMath.Bell(d, 0.045f);
                float glow = EffectMath.Bell(d, 0.18f) * 0.35f;
                RgbColor c = RgbColor.Lerp(ctx.Theme.Get(x), RgbColor.White, line * 0.6f);
                colors[i] = c.Scale(0.02f + EffectMath.Clamp(line + glow, 0f, 1f));
            }
        }
    }

    public sealed class SnakeEffect : EffectBase
    {
        public override string Id { get { return "snake"; } }
        public override string DisplayName { get { return "游走光带"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float head = EffectMath.Frac(ctx.AnimationTime * 0.22f) * colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                float behind = head - i;
                if (behind < 0f) behind += colors.Length;
                float tailLen = 18f;
                float amount = behind < tailLen ? EffectMath.Clamp(1f - behind / tailLen, 0f, 1f) : 0f;
                amount = amount * amount;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(i / (float)colors.Length + ctx.AnimationTime * 0.04f));
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class HeartbeatEffect : EffectBase
    {
        public override string Id { get { return "heartbeat"; } }
        public override string DisplayName { get { return "心跳"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float t = EffectMath.Frac(ctx.AnimationTime * 0.55f);
            float p1 = EffectMath.Bell(t - 0.12f, 0.035f);
            float p2 = EffectMath.Bell(t - 0.24f, 0.045f) * 0.72f;
            float pulse = EffectMath.Clamp(p1 + p2, 0f, 1f);
            KeyboardLayout layout = ctx.Layout;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * 2f;
                float dy = (y - 0.5f) * 2f;
                float center = EffectMath.Bell((float)Math.Sqrt(dx * dx + dy * dy) - pulse * 0.4f, 0.5f);
                RgbColor c = ctx.Theme.Get(0.02f);
                colors[i] = c.Scale(0.02f + pulse * (0.6f + 0.4f * center));
            }
        }
    }

    public sealed class ColorCycleEffect : EffectBase
    {
        public override string Id { get { return "color_cycle"; } }
        public override string DisplayName { get { return "整体变色"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float t = ctx.AnimationTime * 0.10f;
            float breath = 0.72f + 0.28f * (0.5f + 0.5f * (float)Math.Sin(ctx.AnimationTime * 1.2f));
            RgbColor c = ctx.Theme.Get(t).Scale(breath);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = c;
        }
    }

    public sealed class SpiralEffect : EffectBase
    {
        public override string Id { get { return "spiral"; } }
        public override string DisplayName { get { return "螺旋旋转"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.5f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * 2.2f;
                float dy = (y - 0.5f) * 1.4f;
                float radius = (float)Math.Sqrt(dx * dx + dy * dy);
                float angle = (float)Math.Atan2(dy, dx) / ((float)Math.PI * 2f);
                float v = EffectMath.Frac(angle + radius * 0.6f - t * 0.25f);
                RgbColor c = ctx.Theme.Get(v);
                float arm = 0.5f + 0.5f * (float)Math.Sin(2f * (float)Math.PI * (angle * 2f + radius * 0.7f - t * 0.3f));
                colors[i] = c.Scale(0.12f + 0.88f * arm);
            }
        }
    }

    public sealed class SparkleEffect : EffectBase
    {
        public override string Id { get { return "sparkle"; } }
        public override string DisplayName { get { return "随机星点"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float step = (float)Math.Floor(ctx.AnimationTime * 7f);
            for (int i = 0; i < colors.Length; i++)
            {
                float h = EffectMath.Hash(i * 101 + (int)step * 37);
                float amount = h > 0.92f ? (h - 0.92f) / 0.08f : 0f;
                RgbColor c = ctx.Theme.Get(EffectMath.Hash(i * 19 + (int)step));
                colors[i] = c.Scale(0.02f + 0.98f * amount * amount);
            }
        }
    }

    public sealed class ClockEffect : EffectBase
    {
        private static readonly Dictionary<char, string> Glyphs = CreateGlyphs();

        private static Dictionary<char, string> CreateGlyphs()
        {
            Dictionary<char, string> g = new Dictionary<char, string>();
            g['0'] = "111101101101111";
            g['1'] = "010110010010111";
            g['2'] = "111001111100111";
            g['3'] = "111001011001111";
            g['4'] = "101101111001001";
            g['5'] = "111100111001111";
            g['6'] = "111100111101111";
            g['7'] = "111001001010010";
            g['8'] = "111101111101111";
            g['9'] = "111101111001111";
            g[':'] = "000010000010000";
            g[' '] = "000000000000000";
            return g;
        }

        public override string Id { get { return "clock"; } }
        public override string DisplayName { get { return "时间显示"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            DateTime now = DateTime.Now;
            string text = now.ToString("HH:mm", CultureInfo.InvariantCulture);
            const int gw = 3, gh = 5, adv = 4;
            int width = text.Length * adv - 1;
            int startCol = (KeyboardLayout.ColumnCount - width) / 2;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                RgbColor c = ctx.Theme.Primary.Scale(0.015f);
                int sx = col - startCol;
                if (sx >= 0 && sx < width && row >= 0 && row < gh)
                {
                    int chIdx = sx / adv;
                    int gx = sx % adv;
                    if (gx < gw && chIdx < text.Length)
                    {
                        string glyph;
                        if (Glyphs.TryGetValue(text[chIdx], out glyph) && glyph[row * gw + gx] == '1')
                            c = ctx.Theme.Get(col / (float)(KeyboardLayout.ColumnCount - 1));
                    }
                }
                colors[i] = c;
            }
        }
    }

    public sealed class ScreenEdgeEffect : EffectBase
    {
        public override string Id { get { return "screen_edge"; } }
        public override string DisplayName { get { return "屏幕边缘光"; } }
        public override bool NeedsScreen { get { return true; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float edge = Math.Max(Math.Abs(x - 0.5f) * 2f, Math.Abs(y - 0.5f) * 2f);
                RgbColor sampled = ctx.Screen.GetColorAt(x, y);
                colors[i] = sampled.Scale(0.05f + 0.95f * edge * edge);
            }
        }
    }

    public sealed class ScreenAmbientEffect : EffectBase
    {
        private RgbColor _smoothed;
        private bool _populated;

        public override string Id { get { return "screen_ambient"; } }
        public override string DisplayName { get { return "屏幕氛围呼吸"; } }
        public override bool NeedsScreen { get { return true; } }

        public override void Reset()
        {
            _populated = false;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            if (!_populated)
            {
                _smoothed = ctx.Screen.AverageColor;
                _populated = true;
            }
            else
            {
                float alpha = 0.12f + (1f - ctx.Smoothing) * 0.4f;
                _smoothed = RgbColor.Lerp(_smoothed, ctx.Screen.AverageColor, alpha);
            }
            float breath = 0.55f + 0.45f * (0.5f + 0.5f * (float)Math.Sin(ctx.AnimationTime * 0.9f));
            RgbColor c = _smoothed.Scale(breath);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = c;
        }
    }

    public sealed class WaveInterferenceEffect : EffectBase
    {
        public override string Id { get { return "wave_interference"; } }
        public override string DisplayName { get { return "双波干涉"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.8f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float d1 = (float)Math.Sqrt((x - 0.25f) * (x - 0.25f) + (y - 0.5f) * (y - 0.5f));
                float d2 = (float)Math.Sqrt((x - 0.75f) * (x - 0.75f) + (y - 0.5f) * (y - 0.5f));
                float w = 0.5f + 0.5f * (float)Math.Sin((d1 + d2) * 14f - t * 2.2f);
                float beat = 0.5f + 0.5f * (float)Math.Sin((d1 - d2) * 10f + t * 1.3f);
                float amount = w * beat;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(amount * 0.6f + t * 0.05f));
                colors[i] = c.Scale(0.06f + 0.94f * amount);
            }
        }
    }

    public sealed class DnaHelixEffect : EffectBase
    {
        public override string Id { get { return "dna_helix"; } }
        public override string DisplayName { get { return "双螺旋"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.7f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float phase = x * 6.5f - t;
                float strandA = EffectMath.Bell(y - (0.5f + 0.35f * (float)Math.Sin(phase)), 0.11f);
                float strandB = EffectMath.Bell(y - (0.5f - 0.35f * (float)Math.Sin(phase)), 0.11f);
                float rung = (float)Math.Abs(Math.Sin(phase)) < 0.14f
                    ? EffectMath.Clamp(1f - Math.Abs(y - 0.5f) / 0.4f, 0f, 1f) * 0.55f
                    : 0f;
                float amount = EffectMath.Clamp(strandA + strandB + rung, 0f, 1f);
                RgbColor c = ctx.Theme.Get(strandA > strandB ? 0.15f : 0.75f);
                colors[i] = c.Scale(0.03f + 0.97f * amount);
            }
        }
    }

    public sealed class ColorSweepEffect : EffectBase
    {
        public override string Id { get { return "color_sweep"; } }
        public override string DisplayName { get { return "彩虹扫掠"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.16f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float pos = EffectMath.Frac(t + y * 0.12f);
                float d = Math.Abs(x - pos);
                d = Math.Min(d, 1f - d);
                float band = EffectMath.Bell(d, 0.16f);
                RgbColor c = ctx.Theme.Get(pos);
                colors[i] = c.Scale(0.04f + 0.96f * band);
            }
        }
    }

    public sealed class BreathWaveEffect : EffectBase
    {
        public override string Id { get { return "breath_wave"; } }
        public override string DisplayName { get { return "呼吸波浪"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime;
            float breath = 0.25f + 0.75f * (0.5f + 0.5f * (float)Math.Sin(t * 1.1f));
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float wave = 0.5f + 0.5f * (float)Math.Sin((x * 2.5f + y) * (float)Math.PI - t * 1.4f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(x * 0.35f + y * 0.2f + t * 0.03f));
                colors[i] = c.Scale(breath * (0.35f + 0.65f * wave));
            }
        }
    }

    public sealed class AudioTypingEffect : EffectBase
    {
        private sealed class Wave
        {
            public float Start;
            public float X;
            public int Row;
            public byte Usage;
        }

        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<Wave> _waves = new List<Wave>();
        private readonly List<byte> _newUsages = new List<byte>();
        private float _localTime;

        public override string Id { get { return "audio_typing"; } }
        public override string DisplayName { get { return "音浪打字"; } }

        public override void Reset()
        {
            _waves.Clear();
            _localTime = 0f;
            _watcher.Reset();
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _localTime += ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);
            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            for (int i = 0; i < _newUsages.Count; i++)
            {
                int led = layout.FindLedByUsage(_newUsages[i]);
                if (led < 0) continue;
                Wave w = new Wave();
                w.Start = _localTime;
                w.X = (float)layout.Lamps[led].XNorm;
                w.Row = layout.RowOfLed[led];
                w.Usage = _newUsages[i];
                _waves.Add(w);
                if (_waves.Count > 12) _waves.RemoveAt(0);
            }
            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                float age = _localTime - _waves[i].Start;
                float maxAge = GlobalKeyPoller.IsUsageHeld(_waves[i].Usage) ? 1.4f : 0.45f;
                if (age > maxAge) _waves.RemoveAt(i);
            }

            float audio = EffectMath.Clamp(ctx.Overall * 1.2f + ctx.Bass * 0.4f, 0f, 1f);
            for (int i = 0; i < colors.Length; i++)
            {
                float x = (float)layout.Lamps[i].XNorm;
                int row = layout.RowOfLed[i];
                RgbColor baseColor = ctx.Theme.Get(x).Scale(0.03f + audio * 0.45f);
                float best = 0f;
                RgbColor bestColor = baseColor;
                for (int w = 0; w < _waves.Count; w++)
                {
                    Wave wa = _waves[w];
                    float age = _localTime - wa.Start;
                    float maxAge = GlobalKeyPoller.IsUsageHeld(wa.Usage) ? 1.4f : 0.45f;
                    float fade = EffectMath.Clamp(1f - age / maxAge, 0f, 1f);
                    float dx = (x - wa.X) * (KeyboardLayout.ColumnCount - 1);
                    float dy = row - wa.Row;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float ring = EffectMath.Bell(dist - age * 8f, 1.1f) * fade;
                    if (ring > best)
                    {
                        best = ring;
                        bestColor = RgbColor.Lerp(ctx.Theme.Get(wa.X), RgbColor.White, 0.35f);
                    }
                }
                colors[i] = RgbColor.Lerp(baseColor, bestColor, EffectMath.Clamp(best, 0f, 1f));
            }
        }
    }
}
