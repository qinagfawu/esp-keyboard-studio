using System;
using System.Collections.Generic;
using System.Globalization;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 第二批扩展光效。沿用 EffectMath 与现有 30Hz 写入上限。
    /// </summary>

    public sealed class PinwheelEffect : EffectBase
    {
        public override string Id { get { return "pinwheel"; } }
        public override string DisplayName { get { return "风车旋转"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.5f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * 2.2f;
                float dy = (y - 0.5f) * 1.6f;
                float angle = (float)Math.Atan2(dy, dx) / ((float)Math.PI * 2f);
                float blade = EffectMath.Frac(angle * 4f - t);
                float amount = 0.5f + 0.5f * (float)Math.Sin((float)Math.PI * blade);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(angle + t * 0.1f));
                colors[i] = c.Scale(0.08f + 0.92f * amount * amount);
            }
        }
    }

    public sealed class VortexEffect : EffectBase
    {
        public override string Id { get { return "vortex"; } }
        public override string DisplayName { get { return "漩涡"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.6f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * 2.2f;
                float dy = (y - 0.5f) * 1.6f;
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                float angle = (float)Math.Atan2(dy, dx) / ((float)Math.PI * 2f);
                float v = EffectMath.Frac(angle * 2f + r * 1.1f - t);
                float arm = EffectMath.Bell(v - 0.5f, 0.22f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(r * 0.5f + t * 0.08f));
                colors[i] = c.Scale(0.05f + 0.95f * arm);
            }
        }
    }

    public sealed class RadarEffect : EffectBase
    {
        public override string Id { get { return "radar"; } }
        public override string DisplayName { get { return "雷达扫描"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float sweep = EffectMath.Frac(ctx.AnimationTime * 0.28f);
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * 2.2f;
                float dy = (y - 0.5f) * 1.6f;
                float angle = EffectMath.Frac((float)Math.Atan2(dy, dx) / ((float)Math.PI * 2f));
                float behind = sweep - angle;
                if (behind < 0f) behind += 1f;
                float trail = behind < 0.28f ? EffectMath.Clamp(1f - behind / 0.28f, 0f, 1f) : 0f;
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                float rings = 0.5f + 0.5f * (float)Math.Sin(r * 22f);
                RgbColor c = ctx.Theme.Get(0.33f);
                colors[i] = c.Scale(0.03f + trail * (0.55f + 0.45f * rings));
            }
        }
    }

    public sealed class CrossBeamEffect : EffectBase
    {
        public override string Id { get { return "cross_beam"; } }
        public override string DisplayName { get { return "十字光束"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.35f;
            float px = 0.5f + 0.45f * (float)Math.Sin(t * 1.7f);
            float py = 0.5f + 0.45f * (float)Math.Sin(t * 1.1f + 1.2f);
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float h = EffectMath.Bell(x - px, 0.06f);
                float v = EffectMath.Bell(y - py, 0.14f);
                float amount = EffectMath.Clamp(h + v, 0f, 1f);
                RgbColor c = ctx.Theme.Get(h > v ? 0.1f : 0.6f);
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class MoireEffect : EffectBase
    {
        public override string Id { get { return "moire"; } }
        public override string DisplayName { get { return "莫尔条纹"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.4f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float a = (float)Math.Sin((x * 11f + y * 3f + t) * (float)Math.PI);
                float b = (float)Math.Sin((x * 10.3f - y * 4f - t * 0.8f) * (float)Math.PI);
                float amount = 0.5f + 0.5f * a * b;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(amount * 0.5f + t * 0.06f));
                colors[i] = c.Scale(0.08f + 0.92f * amount);
            }
        }
    }

    public sealed class RippleRainEffect : EffectBase
    {
        private sealed class Drop
        {
            public float Start;
            public float X;
            public float Y;
        }
        private readonly List<Drop> _drops = new List<Drop>();
        private float _localTime;
        private float _nextDrop;

        public override string Id { get { return "ripple_rain"; } }
        public override string DisplayName { get { return "涟漪雨"; } }
        public override void Reset() { _drops.Clear(); _localTime = 0f; _nextDrop = 0f; }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _localTime += ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);
            if (_localTime >= _nextDrop)
            {
                _nextDrop = _localTime + 0.32f;
                Drop d = new Drop();
                d.Start = _localTime;
                d.X = EffectMath.Hash((int)(_localTime * 100f) * 7 + 3);
                d.Y = EffectMath.Hash((int)(_localTime * 100f) * 13 + 9);
                _drops.Add(d);
                if (_drops.Count > 8) _drops.RemoveAt(0);
            }
            for (int i = _drops.Count - 1; i >= 0; i--)
                if (_localTime - _drops[i].Start > 1.8f) _drops.RemoveAt(i);

            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float best = 0f;
                for (int d = 0; d < _drops.Count; d++)
                {
                    float age = _localTime - _drops[d].Start;
                    float radius = age * 0.9f;
                    float dx = (x - _drops[d].X) * 1.5f;
                    float dy = (y - _drops[d].Y);
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float ring = EffectMath.Bell(dist - radius, 0.08f) * EffectMath.Clamp(1f - age / 1.8f, 0f, 1f);
                    if (ring > best) best = ring;
                }
                colors[i] = ctx.Theme.Get(x).Scale(0.02f + 0.98f * best);
            }
        }
    }

    public sealed class WaterRippleEffect : EffectBase
    {
        public override string Id { get { return "water_ripple"; } }
        public override string DisplayName { get { return "水波荡漾"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float d = (float)Math.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));
                float v = 0.5f + 0.5f * (float)Math.Sin(d * 26f - t * 3.2f);
                v *= 0.6f + 0.4f * (0.5f + 0.5f * (float)Math.Sin(x * 9f + t * 1.1f));
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(v * 0.4f + t * 0.04f));
                colors[i] = c.Scale(0.08f + 0.92f * v);
            }
        }
    }

    public sealed class CloudDriftEffect : EffectBase
    {
        public override string Id { get { return "cloud_drift"; } }
        public override string DisplayName { get { return "云雾流动"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.25f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float n = (float)Math.Sin(x * 2.8f + t) * (float)Math.Cos(y * 3.1f - t * 0.7f)
                        + 0.5f * (float)Math.Sin(x * 5.4f - y * 2.2f + t * 1.3f);
                float v = EffectMath.Smooth(n * 0.4f + 0.5f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(v * 0.5f + t * 0.05f));
                colors[i] = c.Scale(0.12f + 0.88f * v);
            }
        }
    }

    public sealed class FringeEffect : EffectBase
    {
        public override string Id { get { return "interference_fringe"; } }
        public override string DisplayName { get { return "双缝条纹"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.5f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float d1 = (float)Math.Sqrt((x - 0.35f) * (x - 0.35f) + (y - 0.5f) * (y - 0.5f));
                float d2 = (float)Math.Sqrt((x - 0.65f) * (x - 0.65f) + (y - 0.5f) * (y - 0.5f));
                float v = 0.5f + 0.5f * (float)Math.Cos((d1 - d2) * 30f - t * 2f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(x * 0.5f + t * 0.05f));
                colors[i] = c.Scale(0.06f + 0.94f * v * v);
            }
        }
    }

    public sealed class DiagonalSweepEffect : EffectBase
    {
        public override string Id { get { return "diagonal_sweep"; } }
        public override string DisplayName { get { return "斜线扫掠"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.32f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float pos = EffectMath.Frac(t + y * 0.25f);
                float d = Math.Abs(x - pos);
                d = Math.Min(d, 1f - d);
                float band = EffectMath.Bell(d, 0.09f);
                RgbColor c = ctx.Theme.Get(pos);
                colors[i] = c.Scale(0.03f + 0.97f * band);
            }
        }
    }

    public sealed class SnowEffect : EffectBase
    {
        private readonly float[] _offsets = new float[KeyboardLayout.ColumnCount];
        private bool _init;

        public override string Id { get { return "snow"; } }
        public override string DisplayName { get { return "飘雪"; } }
        public override void Reset() { _init = false; }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            if (!_init)
            {
                for (int c = 0; c < KeyboardLayout.ColumnCount; c++)
                    _offsets[c] = EffectMath.Hash(c * 23 + 5) * 8f;
                _init = true;
            }
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * Math.Min(ctx.Speed, 1.5f);
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                float y = layout.RowOfLed[i];
                float phase = EffectMath.Frac((y + _offsets[col] + t * (0.5f + EffectMath.Hash(col * 11) * 0.5f)) / 3f);
                float flake = EffectMath.Bell(phase - 0.5f, 0.09f);
                RgbColor c = RgbColor.Lerp(ctx.Theme.Get(0.8f), RgbColor.White, 0.6f);
                colors[i] = c.Scale(0.02f + 0.98f * flake);
            }
        }
    }

    public sealed class LightningEffect : EffectBase
    {
        private float _nextFlash = 2f;
        private float _flashAge = 10f;
        private int _seed;

        public override string Id { get { return "lightning"; } }
        public override string DisplayName { get { return "闪电"; } }
        public override void Reset() { _nextFlash = 2f; _flashAge = 10f; }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float dt = ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);
            _flashAge += dt;
            if (_flashAge >= _nextFlash)
            {
                _flashAge = 0f;
                _nextFlash = 1.5f + EffectMath.Hash(_seed++ * 17 + 3) * 3.5f;
            }
            float intensity = _flashAge < 0.08f ? 1f
                : (_flashAge < 0.16f ? 0.15f
                : (_flashAge < 0.24f ? 0.75f
                : EffectMath.Clamp(1f - (_flashAge - 0.24f) / 0.35f, 0f, 1f)));
            float boltCol = EffectMath.Hash(_seed * 31 + 7) * 14f;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                float jag = (float)Math.Sin(row * 2.3f + _seed) * 1.2f;
                float d = Math.Abs(col - (boltCol + jag));
                float bolt = EffectMath.Bell(d, 0.9f) * intensity;
                float ambient = intensity * 0.25f;
                RgbColor c = RgbColor.Lerp(ctx.Theme.Get(0.7f), RgbColor.White, bolt);
                colors[i] = c.Scale(0.02f + EffectMath.Clamp(bolt + ambient, 0f, 1f));
            }
        }
    }

    public sealed class RowChaseEffect : EffectBase
    {
        public override string Id { get { return "row_chase"; } }
        public override string DisplayName { get { return "逐行点亮"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float head = EffectMath.Frac(ctx.AnimationTime * 0.6f) * KeyboardLayout.RowCount * 2f;
            for (int i = 0; i < colors.Length; i++)
            {
                float row = layout.RowOfLed[i];
                float d = Math.Abs(row - head);
                float amount = EffectMath.Bell(d, 0.7f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(row / 6f + ctx.AnimationTime * 0.05f));
                colors[i] = c.Scale(0.03f + 0.97f * amount);
            }
        }
    }

    public sealed class ColumnChaseEffect : EffectBase
    {
        public override string Id { get { return "column_chase"; } }
        public override string DisplayName { get { return "逐列点亮"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float head = EffectMath.Frac(ctx.AnimationTime * 0.35f) * KeyboardLayout.ColumnCount * 2f;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                float d = Math.Abs(col - head);
                float amount = EffectMath.Bell(d, 1.1f);
                RgbColor c = ctx.Theme.Get(col / 15f);
                colors[i] = c.Scale(0.03f + 0.97f * amount);
            }
        }
    }

    public sealed class KeyChaseEffect : EffectBase
    {
        public override string Id { get { return "key_chase"; } }
        public override string DisplayName { get { return "逐键点亮"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float head = EffectMath.Frac(ctx.AnimationTime * 0.18f) * colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                float behind = head - i;
                if (behind < 0f) behind += colors.Length;
                float amount = behind < 10f ? EffectMath.Clamp(1f - behind / 10f, 0f, 1f) : 0f;
                RgbColor c = ctx.Theme.Get(i / (float)colors.Length);
                colors[i] = c.Scale(0.02f + 0.98f * amount * amount);
            }
        }
    }

    public sealed class SerpentineEffect : EffectBase
    {
        public override string Id { get { return "serpentine"; } }
        public override string DisplayName { get { return "蛇形扫描"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float head = EffectMath.Frac(ctx.AnimationTime * 0.2f) * colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                int index = row % 2 == 0 ? row * 15 + col : row * 15 + (14 - col);
                float behind = head - index;
                if (behind < 0f) behind += colors.Length;
                float amount = behind < 14f ? EffectMath.Clamp(1f - behind / 14f, 0f, 1f) : 0f;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(index / (float)colors.Length + ctx.AnimationTime * 0.03f));
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class ChaseReverseEffect : EffectBase
    {
        public override string Id { get { return "chase_reverse"; } }
        public override string DisplayName { get { return "双向跑马灯"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float period = EffectMath.Frac(ctx.AnimationTime * 0.3f);
            float pos = period < 0.5f ? period * 2f : (1f - period) * 2f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float amount = EffectMath.Bell(x - pos, 0.08f);
                RgbColor c = ctx.Theme.Get(x);
                colors[i] = c.Scale(0.03f + 0.97f * amount);
            }
        }
    }

    public sealed class PhaseBreathEffect : EffectBase
    {
        public override string Id { get { return "phase_breath"; } }
        public override string DisplayName { get { return "错相呼吸"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 1.4f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float wave = 0.5f + 0.5f * (float)Math.Sin(t - (x * 2f + y) * (float)Math.PI);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(x * 0.5f + t * 0.02f));
                colors[i] = c.Scale(0.06f + 0.94f * wave * wave);
            }
        }
    }

    public sealed class PixelFlickerEffect : EffectBase
    {
        public override string Id { get { return "pixel_flicker"; } }
        public override string DisplayName { get { return "随机脉冲"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            int step = (int)(ctx.AnimationTime * 12f);
            for (int i = 0; i < colors.Length; i++)
            {
                float h = EffectMath.Hash(i * 71 + step * 19);
                float amount = h > 0.80f ? 0.35f + 0.65f * ((h - 0.80f) / 0.20f) : 0f;
                RgbColor c = ctx.Theme.Get(EffectMath.Hash(i * 7 + step * 3));
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class NeonSignEffect : EffectBase
    {
        public override string Id { get { return "neon_sign"; } }
        public override string DisplayName { get { return "霓虹灯管"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = ctx.AnimationTime * 0.4f;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                float seg = EffectMath.Frac(t + col * 0.06f + row * 0.09f);
                float tube = seg < 0.08f ? 0.2f : (seg < 0.72f ? 1f : 0.2f);
                float flicker = EffectMath.Hash((int)(ctx.Time * 20f) * 13 + i) > 0.985f ? 0.35f : 1f;
                RgbColor c = ctx.Theme.Get(col / 15f);
                colors[i] = c.Scale(tube * flicker);
            }
        }
    }

    public sealed class EcgEffect : EffectBase
    {
        public override string Id { get { return "ecg"; } }
        public override string DisplayName { get { return "心电波形"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float t = EffectMath.Frac(ctx.AnimationTime * 0.30f);
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float row = layout.RowOfLed[i];
                float d = x - t;
                float p = EffectMath.Bell(d + 0.14f, 0.02f) * 0.35f
                        - EffectMath.Bell(d + 0.07f, 0.015f) * 0.25f
                        + EffectMath.Bell(d, 0.012f) * 1.0f
                        - EffectMath.Bell(d - 0.03f, 0.018f) * 0.4f
                        + EffectMath.Bell(d + 0.19f, 0.03f) * 0.28f;
                float targetRow = 3f - p * 2.6f;
                float amount = EffectMath.Bell(row - targetRow, 0.55f);
                RgbColor c = p > 0.6f ? new RgbColor(255, 60, 60) : ctx.Theme.Get(0.35f);
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class ColorBlocksEffect : EffectBase
    {
        private int _step = -1;
        private readonly float[] _block = new float[KeyboardLayout.ColumnCount];

        public override string Id { get { return "color_blocks"; } }
        public override string DisplayName { get { return "随机色块"; } }
        public override void Reset() { _step = -1; }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            int now = (int)(ctx.AnimationTime * 2.2f);
            if (now != _step)
            {
                _step = now;
                for (int c = 0; c < _block.Length; c++)
                    _block[c] = EffectMath.Hash(now * 41 + c * 13);
            }
            KeyboardLayout layout = ctx.Layout;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                colors[i] = ctx.Theme.Get(_block[col]).Scale(0.85f);
            }
        }
    }

    public sealed class SpectrumWaterfallEffect : EffectBase
    {
        private const int Columns = 15;
        private readonly float[][] _history = new float[6][];
        private int _tick;

        public override string Id { get { return "spectrum_waterfall"; } }
        public override string DisplayName { get { return "频谱瀑布"; } }

        public override void Reset()
        {
            for (int r = 0; r < 6; r++) _history[r] = new float[Columns];
            _tick = 0;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            if (_history[0] == null) Reset();
            _tick++;
            if (_tick % 3 == 0)
            {
                for (int r = 5; r > 0; r--)
                    Array.Copy(_history[r - 1], _history[r], Columns);
                float[] bands = ctx.Bands;
                for (int c = 0; c < Columns; c++)
                {
                    int start = c * bands.Length / Columns;
                    int end = (c + 1) * bands.Length / Columns;
                    float max = 0f;
                    for (int b = start; b < end && b < bands.Length; b++)
                        if (bands[b] > max) max = bands[b];
                    _history[0][c] = max;
                }
            }
            KeyboardLayout layout = ctx.Layout;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                float level = _history[row][col];
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(col / 15f + row * 0.06f + ctx.AnimationTime * 0.03f));
                colors[i] = c.Scale(0.03f + 0.97f * EffectMath.Clamp(level * 1.3f, 0f, 1f));
            }
        }
    }

    public sealed class SpectrumMirrorEffect : EffectBase
    {
        private const int Columns = 15;
        private readonly float[] _levels = new float[Columns];

        public override string Id { get { return "spectrum_mirror"; } }
        public override string DisplayName { get { return "镜像频谱"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            for (int c = 0; c < Columns; c++)
            {
                int b = (int)(Math.Abs(c - 7f) / 7f * (bands.Length - 1));
                _levels[c] = bands[b];
            }
            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                int effCol = (int)EffectMath.EffCol(ctx, col);
                float level = _levels[effCol];
                float rowFromBottom = (KeyboardLayout.RowCount - 1 - row) / (float)(KeyboardLayout.RowCount - 1);
                float amount = EffectMath.Clamp(level * 1.4f - rowFromBottom, 0f, 1f) * 6f;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(effCol / 15f));
                colors[i] = c.Scale(0.02f + 0.98f * EffectMath.Clamp(amount, 0f, 1f));
            }
        }
    }

    public sealed class BassStrobeEffect : EffectBase
    {
        public override string Id { get { return "bass_strobe"; } }
        public override string DisplayName { get { return "低音爆闪"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float hit = EffectMath.Clamp(ctx.Beat * 0.8f + ctx.Bass * 0.5f, 0f, 1f);
            RgbColor c = RgbColor.Lerp(ctx.Theme.Get(ctx.AnimationTime * 0.05f), RgbColor.White, hit * 0.7f);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = c.Scale(0.05f + 0.95f * hit * hit);
        }
    }

    public sealed class TrebleShimmerEffect : EffectBase
    {
        public override string Id { get { return "treble_shimmer"; } }
        public override string DisplayName { get { return "高频闪烁"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            float treble = 0f;
            int start = bands.Length * 2 / 3;
            for (int b = start; b < bands.Length; b++) treble += bands[b];
            treble = EffectMath.Clamp(treble / (bands.Length - start) * 2.2f, 0f, 1f);
            int step = (int)(ctx.AnimationTime * 16f);
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float h = EffectMath.Hash(i * 53 + step * 11);
                float amount = h > (1f - treble * 0.6f) ? 1f : 0f;
                RgbColor c = RgbColor.Lerp(ctx.Theme.Get(x), RgbColor.White, 0.5f);
                colors[i] = c.Scale(0.02f + 0.98f * amount);
            }
        }
    }

    public sealed class AudioTemperatureEffect : EffectBase
    {
        public override string Id { get { return "audio_temperature"; } }
        public override string DisplayName { get { return "音频冷暖"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float warmth = EffectMath.Clamp(ctx.Bass * 1.6f - ctx.Overall * 0.4f, 0f, 1f);
            RgbColor cold = new RgbColor(40, 140, 255);
            RgbColor warm = new RgbColor(255, 90, 20);
            RgbColor c = RgbColor.Lerp(cold, warm, warmth);
            c = RgbColor.Lerp(c, ctx.Theme.Get(warmth), 0.35f);
            float level = 0.15f + 0.85f * EffectMath.Clamp(ctx.Overall * 1.3f, 0f, 1f);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = c.Scale(level);
        }
    }

    public sealed class AudioSpiralEffect : EffectBase
    {
        public override string Id { get { return "audio_spiral"; } }
        public override string DisplayName { get { return "音频螺旋"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            float t = ctx.AnimationTime * 0.4f;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float dx = (x - 0.5f) * 2.2f;
                float dy = (y - 0.5f) * 1.6f;
                float angle = EffectMath.Frac((float)Math.Atan2(dy, dx) / ((float)Math.PI * 2f));
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                int b = (int)(EffectMath.Frac(angle + r * 0.3f - t * 0.2f) * bands.Length);
                float amount = EffectMath.Clamp(bands[b] * 1.4f, 0f, 1f);
                RgbColor c = ctx.Theme.Get(angle);
                colors[i] = c.Scale(0.03f + 0.97f * amount);
            }
        }
    }

    public sealed class BeatFlashEffect : EffectBase
    {
        public override string Id { get { return "beat_flash"; } }
        public override string DisplayName { get { return "节拍频闪"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            bool on = ctx.Beat > 0.45f;
            bool alt = ((int)(ctx.AnimationTime * 4f) % 2) == 0;
            RgbColor c = ctx.Theme.Get(alt ? 0.1f : 0.6f);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = c.Scale(on ? 1f : 0.03f);
        }
    }

    public sealed class StereoBalanceEffect : EffectBase
    {
        public override string Id { get { return "stereo_balance"; } }
        public override string DisplayName { get { return "立体声平衡"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            int half = bands.Length / 2;
            float left = 0f, right = 0f;
            for (int b = 0; b < half; b++) left += bands[b];
            for (int b = half; b < bands.Length; b++) right += bands[b];
            left /= half;
            right /= half;
            float total = left + right + 0.001f;
            float balance = (right - left) / total;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float pos = 0.5f + balance * 0.45f;
                float marker = EffectMath.Bell(x - pos, 0.05f);
                float bg = 0.04f + 0.16f * EffectMath.Clamp(total, 0f, 1f);
                RgbColor c = x < pos ? ctx.Theme.Get(0.1f) : ctx.Theme.Get(0.7f);
                c = RgbColor.Lerp(c, RgbColor.White, marker * 0.7f);
                colors[i] = c.Scale(bg + marker * 0.95f);
            }
        }
    }

    public sealed class AudioHeatEffect : EffectBase
    {
        private readonly float[] _heat = new float[KeyboardLayout.ColumnCount];

        public override string Id { get { return "audio_heat"; } }
        public override string DisplayName { get { return "音频热力"; } }
        public override void Reset() { Array.Clear(_heat, 0, _heat.Length); }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            float decay = 1f - EffectMath.Clamp(ctx.DeltaTime * 1.5f, 0f, 1f);
            for (int c = 0; c < _heat.Length; c++)
            {
                int b = c * bands.Length / _heat.Length;
                _heat[c] = Math.Max(bands[b] * 1.3f, _heat[c] * decay);
            }
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                float h = EffectMath.Clamp(_heat[col], 0f, 1f);
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(h * 0.6f + col * 0.04f));
                colors[i] = c.Scale(0.03f + 0.97f * h);
            }
        }
    }

    public sealed class AudioInvertedSpectrumEffect : EffectBase
    {
        private const int Columns = 15;
        private readonly float[] _levels = new float[Columns];

        public override string Id { get { return "audio_inverted"; } }
        public override string DisplayName { get { return "倒影频谱"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            for (int c = 0; c < Columns; c++)
            {
                int start = c * bands.Length / Columns;
                int end = (c + 1) * bands.Length / Columns;
                float max = 0f;
                for (int b = start; b < end && b < bands.Length; b++)
                    if (bands[b] > max) max = bands[b];
                _levels[c] = max;
            }
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                float rowFromTop = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float amount = EffectMath.Clamp(_levels[col] * 1.4f - rowFromTop, 0f, 1f) * 6f;
                RgbColor c = ctx.Theme.Get(EffectMath.Frac(col / 15f + 0.5f));
                colors[i] = c.Scale(0.02f + 0.98f * EffectMath.Clamp(amount, 0f, 1f));
            }
        }
    }

    public sealed class KeyBurstEffect : EffectBase
    {
        private sealed class Burst
        {
            public float Start;
            public float X;
            public int Row;
        }
        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<Burst> _bursts = new List<Burst>();
        private readonly List<byte> _newUsages = new List<byte>();
        private float _localTime;

        public override string Id { get { return "key_burst"; } }
        public override string DisplayName { get { return "按键爆发"; } }
        public override void Reset() { _bursts.Clear(); _localTime = 0f; _watcher.Reset(); }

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
                Burst b = new Burst();
                b.Start = _localTime;
                b.X = (float)layout.Lamps[led].XNorm;
                b.Row = layout.RowOfLed[led];
                _bursts.Add(b);
                if (_bursts.Count > 8) _bursts.RemoveAt(0);
            }
            for (int i = _bursts.Count - 1; i >= 0; i--)
                if (_localTime - _bursts[i].Start > 0.9f) _bursts.RemoveAt(i);

            for (int i = 0; i < colors.Length; i++)
            {
                float x = (float)layout.Lamps[i].XNorm;
                int row = layout.RowOfLed[i];
                float best = 0f;
                RgbColor bestColor = RgbColor.Black;
                for (int b = 0; b < _bursts.Count; b++)
                {
                    Burst bu = _bursts[b];
                    float age = _localTime - bu.Start;
                    float fade = EffectMath.Clamp(1f - age / 0.9f, 0f, 1f);
                    float dx = (x - bu.X) * (KeyboardLayout.ColumnCount - 1);
                    float dy = row - bu.Row;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float radius = age * 5f;
                    float spark = EffectMath.Bell(dist - radius, 0.9f) * fade;
                    float flash = age < 0.08f ? EffectMath.Bell(dist, 1.5f) : 0f;
                    float amount = Math.Max(spark, flash);
                    if (amount > best)
                    {
                        best = amount;
                        bestColor = RgbColor.Lerp(ctx.Theme.Get(bu.X), RgbColor.White, flash);
                    }
                }
                colors[i] = bestColor.Scale(0.015f + best * 0.985f);
            }
        }
    }

    public sealed class KeyTrailEffect : EffectBase
    {
        private readonly float[] _trail = new float[KeyboardLayout.ExpectedLampCount];
        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<byte> _newUsages = new List<byte>();

        public override string Id { get { return "key_trail"; } }
        public override string DisplayName { get { return "按键尾迹"; } }
        public override void Reset() { Array.Clear(_trail, 0, _trail.Length); _watcher.Reset(); }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            for (int i = 0; i < _newUsages.Count; i++)
            {
                int led = layout.FindLedByUsage(_newUsages[i]);
                if (led >= 0 && led < _trail.Length) _trail[led] = 1f;
            }
            float cool = EffectMath.Clamp(ctx.DeltaTime * 0.9f, 0f, 1f);
            for (int i = 0; i < colors.Length && i < _trail.Length; i++)
            {
                if (GlobalKeyPoller.IsUsageHeld(layout.UsageOfLed[i]))
                    _trail[i] = 1f;
                else
                    _trail[i] = Math.Max(0f, _trail[i] - cool);
                float t = _trail[i];
                RgbColor c = ctx.Theme.Get((float)layout.Lamps[i].XNorm);
                colors[i] = c.Scale(0.02f + 0.98f * t * t);
            }
        }
    }

    public sealed class KeyHoldGlowEffect : EffectBase
    {
        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<byte> _newUsages = new List<byte>();
        private readonly float[] _held = new float[KeyboardLayout.ExpectedLampCount];

        public override string Id { get { return "key_hold_glow"; } }
        public override string DisplayName { get { return "按住常亮"; } }
        public override void Reset() { Array.Clear(_held, 0, _held.Length); _watcher.Reset(); }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            for (int i = 0; i < colors.Length && i < _held.Length; i++)
            {
                bool held = GlobalKeyPoller.IsUsageHeld(layout.UsageOfLed[i]);
                if (held)
                    _held[i] = 1f;
                else
                    _held[i] = Math.Max(0f, _held[i] - ctx.DeltaTime * 1.8f);
                float pulse = 0.85f + 0.15f * (float)Math.Sin(ctx.AnimationTime * 5f);
                RgbColor c = ctx.Theme.Get((float)layout.Lamps[i].XNorm);
                colors[i] = c.Scale(0.015f + 0.985f * _held[i] * pulse);
            }
        }
    }

    public sealed class KeyRowWaveEffect : EffectBase
    {
        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<byte> _newUsages = new List<byte>();
        private float _rowHit;
        private float _rowHold;
        private float _rowTime;

        public override string Id { get { return "key_row_wave"; } }
        public override string DisplayName { get { return "按键行波"; } }
        public override void Reset() { _rowHit = -1f; _rowTime = 0f; _watcher.Reset(); }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            if (_newUsages.Count > 0)
            {
                int led = layout.FindLedByUsage(_newUsages[_newUsages.Count - 1]);
                if (led >= 0)
                {
                    _rowHit = layout.RowOfLed[led];
                    _rowHold = (float)layout.Lamps[led].XNorm;
                    _rowTime = 0f;
                }
            }
            _rowTime += ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);
            for (int i = 0; i < colors.Length; i++)
            {
                int row = layout.RowOfLed[i];
                float x = (float)layout.Lamps[i].XNorm;
                float amount = 0f;
                if (_rowHit >= 0f && _rowTime < 1.2f)
                {
                    float rowFade = EffectMath.Bell(row - _rowHit, 1.2f);
                    float spread = EffectMath.Clamp(_rowTime * 1.8f, 0f, 1.4f);
                    float wave = EffectMath.Bell(Math.Abs(x - _rowHold) - spread, 0.18f);
                    amount = rowFade * wave * EffectMath.Clamp(1f - _rowTime / 1.2f, 0f, 1f);
                }
                RgbColor c = ctx.Theme.Get(x);
                colors[i] = c.Scale(0.015f + 0.985f * amount);
            }
        }
    }

    public sealed class KeyRainbowRingEffect : EffectBase
    {
        private sealed class Ring
        {
            public float Start;
            public float X;
            public int Row;
        }
        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<Ring> _rings = new List<Ring>();
        private readonly List<byte> _newUsages = new List<byte>();
        private float _localTime;

        public override string Id { get { return "key_rainbow_ring"; } }
        public override string DisplayName { get { return "按键彩环"; } }
        public override void Reset() { _rings.Clear(); _localTime = 0f; _watcher.Reset(); }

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
                Ring r = new Ring();
                r.Start = _localTime;
                r.X = (float)layout.Lamps[led].XNorm;
                r.Row = layout.RowOfLed[led];
                _rings.Add(r);
                if (_rings.Count > 10) _rings.RemoveAt(0);
            }
            for (int i = _rings.Count - 1; i >= 0; i--)
                if (_localTime - _rings[i].Start > 1.5f) _rings.RemoveAt(i);

            for (int i = 0; i < colors.Length; i++)
            {
                float x = (float)layout.Lamps[i].XNorm;
                int row = layout.RowOfLed[i];
                float best = 0f;
                float bestHue = 0f;
                for (int r = 0; r < _rings.Count; r++)
                {
                    Ring ri = _rings[r];
                    float age = _localTime - ri.Start;
                    float dx = (x - ri.X) * (KeyboardLayout.ColumnCount - 1);
                    float dy = row - ri.Row;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float ring = EffectMath.Bell(dist - age * 6f, 0.85f) * EffectMath.Clamp(1f - age / 1.5f, 0f, 1f);
                    if (ring > best)
                    {
                        best = ring;
                        bestHue = EffectMath.Frac(dist * 0.1f + age * 0.3f);
                    }
                }
                RgbColor c = best > 0f ? ctx.Theme.Get(bestHue) : ctx.Theme.Primary;
                colors[i] = c.Scale(0.015f + best * 0.985f);
            }
        }
    }

    public sealed class ScreenHueEffect : EffectBase
    {
        public override string Id { get { return "screen_hue"; } }
        public override string DisplayName { get { return "屏幕色相"; } }
        public override bool NeedsScreen { get { return true; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            RgbColor avg = ctx.Screen.AverageColor;
            float max = Math.Max(avg.R, Math.Max(avg.G, avg.B));
            float min = Math.Min(avg.R, Math.Min(avg.G, avg.B));
            float sat = max > 0 ? (max - min) / max : 0f;
            float hue = 0f;
            if (max > min)
            {
                if (max == avg.R) hue = ((avg.G - avg.B) / (max - min) + 6f) % 6f;
                else if (max == avg.G) hue = (avg.B - avg.R) / (max - min) + 2f;
                else hue = (avg.R - avg.G) / (max - min) + 4f;
                hue /= 6f;
            }
            float wave = 0.7f + 0.3f * (0.5f + 0.5f * (float)Math.Sin(ctx.AnimationTime * 1.4f));
            RgbColor c = ctx.Theme.Get(EffectMath.Frac(hue + ctx.AnimationTime * 0.03f));
            for (int i = 0; i < colors.Length; i++)
                colors[i] = c.Scale(wave * (0.4f + 0.6f * sat));
        }
    }

    public sealed class ScreenBlocksEffect : EffectBase
    {
        public override string Id { get { return "screen_blocks"; } }
        public override string DisplayName { get { return "屏幕分区"; } }
        public override bool NeedsScreen { get { return true; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            for (int i = 0; i < colors.Length; i++)
            {
                float x = EffectMath.XNorm(ctx, layout.Lamps[i]);
                float y = layout.RowOfLed[i] / (float)(KeyboardLayout.RowCount - 1);
                float qx = (float)Math.Floor(x * 3f) / 3f + 1f / 6f;
                float qy = (float)Math.Floor(y * 2f) / 2f + 0.25f;
                colors[i] = ctx.Screen.GetColorAt(qx, qy);
            }
        }
    }

    public sealed class TextMarqueeEffect : EffectBase
    {
        private static readonly Dictionary<char, string> Glyphs = CustomTextGlyphs.Create();

        internal static class CustomTextGlyphs
        {
            public static Dictionary<char, string> Create()
            {
                Dictionary<char, string> g = new Dictionary<char, string>();
                g[' '] = "000000000000000";
                string[] letters = new string[]
                {
                    "010101111101101", "110101110101110", "011100100100011", "110101101101110",
                    "111100110100111", "111100110100100", "011100101101011", "101101111101101",
                    "111010010010111", "001001001101010", "101101110101101", "100100100100111",
                    "101111111101101", "101111111111101", "010101101101010", "110101110100100",
                    "010101101111011", "110101110101101", "011100010001110", "111010010010010",
                    "101101101101111", "101101101101010", "101101101111101", "101101010101101",
                    "101101010010010", "111001010100111", "111101101101111", "010110010010111",
                    "111001111100111", "111001011001111", "101101111001001", "111100111001111",
                    "111100111101111", "111001001010010", "111101111101111", "111101111001111"
                };
                for (int i = 0; i < 26; i++) g[(char)('A' + i)] = letters[i];
                for (int i = 0; i < 10; i++) g[(char)('0' + i)] = letters[26 + i];
                g['!'] = "010010010000010"; g['?'] = "110001010000010";
                g['.'] = "000000000000010"; g[','] = "000000000010100";
                g[':'] = "000010000010000"; g['-'] = "000000111000000";
                g['_'] = "000000000000111"; g['/'] = "001001010100100";
                g['+'] = "000010111010000"; g['='] = "000111000111000";
                g['('] = "010100100100010"; g[')'] = "010001001001010";
                g['['] = "110100100100110"; g[']'] = "011001001001011";
                g['#'] = "101111101111101"; g['*'] = "000101010101000";
                g['%'] = "101001010100101"; g['@'] = "010101111100011";
                g['&'] = "110101110101011"; g['$'] = "011110010011110";
                g['|'] = "010010010010010"; g['^'] = "010101000000000";
                g['\''] = "010010000000000"; g['"'] = "101101000000000";
                return g;
            }
        }

        public override string Id { get { return "text_marquee"; } }
        public override string DisplayName { get { return "滚动字幕"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            string text = (ctx.Text ?? string.Empty).ToUpperInvariant();
            if (text.Length == 0) text = "ESP-KEYBOARD STUDIO";
            if (text.Length > 64) text = text.Substring(0, 64);
            const int gw = 3, gh = 5, adv = 4;
            int width = text.Length * adv - 1;
            const int visible = 15;
            int period = width + visible;
            int offset = (int)Math.Floor(ctx.AnimationTime * 6f) % period;
            int startCol = visible - offset;
            RgbColor bg = ctx.Theme.Primary.Scale(0.012f);
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                RgbColor c = bg;
                int sx = col - startCol;
                if (sx >= 0 && sx < width && row >= 0 && row < gh)
                {
                    int ci = sx / adv;
                    int gx = sx % adv;
                    if (gx < gw && ci < text.Length)
                    {
                        string glyph;
                        if (!Glyphs.TryGetValue(text[ci], out glyph)) glyph = Glyphs['?'];
                        if (glyph[row * gw + gx] == '1')
                            c = ctx.Theme.Get(col / (float)(visible - 1));
                    }
                }
                colors[i] = c;
            }
        }
    }

    public sealed class DateTimeEffect : EffectBase
    {
        private static readonly Dictionary<char, string> Glyphs = TextMarqueeEffect.CustomTextGlyphs.Create();

        public override string Id { get { return "date_time"; } }
        public override string DisplayName { get { return "日期时间"; } }
        public override void Reset() { }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            DateTime now = DateTime.Now;
            string text = now.ToString("MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            const int gw = 3, gh = 5, adv = 4;
            int width = text.Length * adv - 1;
            int scroll = (int)Math.Floor(ctx.AnimationTime * 5f);
            int startCol = width <= 15 ? (15 - width) / 2 : 15 - (scroll % (width + 15));
            RgbColor bg = ctx.Theme.Primary.Scale(0.012f);
            for (int i = 0; i < colors.Length; i++)
            {
                int col = (int)EffectMath.EffCol(ctx, layout.ColumnOfLed[i]);
                int row = layout.RowOfLed[i];
                RgbColor c = bg;
                int sx = col - startCol;
                if (sx >= 0 && sx < width && row >= 0 && row < gh)
                {
                    int ci = sx / adv;
                    int gx = sx % adv;
                    if (gx < gw && ci < text.Length)
                    {
                        string glyph;
                        if (!Glyphs.TryGetValue(text[ci], out glyph)) glyph = Glyphs[' '];
                        if (glyph[row * gw + gx] == '1')
                            c = ctx.Theme.Get(col / 14f);
                    }
                }
                colors[i] = c;
            }
        }
    }
}
