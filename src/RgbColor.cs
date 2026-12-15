using System;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 简单的 RGB 颜色类型。所有效果只产生逻辑颜色，最终亮度在输出阶段统一处理。
    /// </summary>
    public struct RgbColor
    {
        public byte R;
        public byte G;
        public byte B;

        public RgbColor(byte r, byte g, byte b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static RgbColor Black
        {
            get { return new RgbColor(0, 0, 0); }
        }

        public static RgbColor White
        {
            get { return new RgbColor(255, 255, 255); }
        }

        public static byte ClampByte(float v)
        {
            if (v <= 0f) return 0;
            if (v >= 255f) return 255;
            return (byte)Math.Round(v);
        }

        public RgbColor Scale(float factor)
        {
            return new RgbColor(ClampByte(R * factor), ClampByte(G * factor), ClampByte(B * factor));
        }

        public static RgbColor Lerp(RgbColor a, RgbColor b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return new RgbColor(
                ClampByte(a.R + (b.R - a.R) * t),
                ClampByte(a.G + (b.G - a.G) * t),
                ClampByte(a.B + (b.B - a.B) * t));
        }

        /// <summary>h 为 0..360，s/v 为 0..1。</summary>
        public static RgbColor FromHsv(float h, float s, float v)
        {
            if (s < 0f) s = 0f;
            if (s > 1f) s = 1f;
            if (v < 0f) v = 0f;
            if (v > 1f) v = 1f;

            h = h % 360f;
            if (h < 0f) h += 360f;

            float c = v * s;
            float x = c * (1f - Math.Abs((h / 60f) % 2f - 1f));
            float m = v - c;
            float r1 = 0f, g1 = 0f, b1 = 0f;

            if (h < 60f) { r1 = c; g1 = x; }
            else if (h < 120f) { r1 = x; g1 = c; }
            else if (h < 180f) { g1 = c; b1 = x; }
            else if (h < 240f) { g1 = x; b1 = c; }
            else if (h < 300f) { r1 = x; b1 = c; }
            else { r1 = c; b1 = x; }

            return new RgbColor(
                ClampByte((r1 + m) * 255f),
                ClampByte((g1 + m) * 255f),
                ClampByte((b1 + m) * 255f));
        }

        public static RgbColor Add(RgbColor a, RgbColor b)
        {
            return new RgbColor(
                (byte)Math.Min(255, a.R + b.R),
                (byte)Math.Min(255, a.G + b.G),
                (byte)Math.Min(255, a.B + b.B));
        }
    }
}
