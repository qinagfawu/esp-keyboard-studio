using System;

namespace EspKeyboardStudio
{
    public sealed class EffectContext
    {
        public KeyboardLayout Layout;
        public Theme Theme;
        public float Time;
        public float AnimationTime;
        public float DeltaTime;
        public float Speed;
        public float Smoothing;
        public bool Flip;
        public float[] Bands;
        public float Bass;
        public float Overall;
        public float Beat;
        public ScreenSampler Screen;
        public string Text = string.Empty;
    }

    public interface IEffect
    {
        string Id { get; }
        string DisplayName { get; }
        bool NeedsScreen { get; }
        void Reset();
        void Render(EffectContext ctx, RgbColor[] colors);
    }

    public abstract class EffectBase : IEffect
    {
        public abstract string Id { get; }
        public abstract string DisplayName { get; }
        public virtual bool NeedsScreen { get { return false; } }
        public virtual void Reset() { }
        public abstract void Render(EffectContext ctx, RgbColor[] colors);

        public override string ToString()
        {
            return DisplayName;
        }

        protected static RgbColor BaseColor(EffectContext ctx)
        {
            if (ctx.Theme.IsRainbow)
            {
                float hue = ctx.AnimationTime * 60f;
                return RgbColor.FromHsv(hue, 1f, 1f);
            }
            return ctx.Theme.Primary;
        }

        protected static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        protected static float Mod1(float v)
        {
            return v - (float)Math.Floor(v);
        }
    }
}
