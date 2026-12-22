using System;
using System.Collections.Generic;

namespace EspKeyboardStudio
{
    public sealed class OffEffect : EffectBase
    {
        public override string Id { get { return "off"; } }
        public override string DisplayName { get { return "熄灭"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            for (int i = 0; i < colors.Length; i++) colors[i] = RgbColor.Black;
        }
    }

    public sealed class StaticEffect : EffectBase
    {
        public override string Id { get { return "static"; } }
        public override string DisplayName { get { return "静态颜色"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            RgbColor c = BaseColor(ctx);
            for (int i = 0; i < colors.Length; i++) colors[i] = c;
        }
    }

    public sealed class BreathingEffect : EffectBase
    {
        public override string Id { get { return "breathing"; } }
        public override string DisplayName { get { return "呼吸"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            float phase = 2f * (float)Math.PI * ctx.AnimationTime * 0.18f;
            float wave = 0.5f + 0.5f * (float)Math.Sin(phase);
            float intensity = 0.08f + 0.92f * wave;
            RgbColor c = BaseColor(ctx).Scale(intensity);
            for (int i = 0; i < colors.Length; i++) colors[i] = c;
        }
    }

    public sealed class RainbowWaveEffect : EffectBase
    {
        public override string Id { get { return "rainbow_wave"; } }
        public override string DisplayName { get { return "彩虹波浪"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                int effCol = ctx.Flip ? (KeyboardLayout.ColumnCount - 1 - col) : col;

                float t = (effCol / 15f + row / 6f * 0.35f) - ctx.AnimationTime * 0.12f;
                RgbColor c = ctx.Theme.Get(Mod1(t));

                float wave = 0.5f + 0.5f * (float)Math.Sin(
                    2.0 * Math.PI * ((row / 6.0 + effCol / 15.0) * 1.5 - ctx.AnimationTime * 0.20));
                float brightness = 0.55f + 0.45f * wave;
                colors[i] = c.Scale(brightness);
            }
        }
    }

    public sealed class AudioSpectrumEffect : EffectBase
    {
        private const int Columns = 15;
        private readonly float[] _levels = new float[Columns];
        private readonly int[] _columnBottom = new int[Columns];
        private readonly int[] _columnTop = new int[Columns];
        private KeyboardLayout _layoutCache;

        public override string Id { get { return "audio_spectrum"; } }
        public override string DisplayName { get { return "音频频谱"; } }

        private void EnsureColumnBounds(KeyboardLayout layout)
        {
            if (ReferenceEquals(_layoutCache, layout)) return;
            _layoutCache = layout;
            for (int c = 0; c < Columns; c++)
            {
                _columnBottom[c] = -1;
                _columnTop[c] = int.MaxValue;
            }
            for (int i = 0; i < layout.LedCount; i++)
            {
                int c = layout.ColumnOfLed[i];
                if (c < 0 || c >= Columns) continue;
                int r = layout.RowOfLed[i];
                if (r > _columnBottom[c]) _columnBottom[c] = r;
                if (r < _columnTop[c]) _columnTop[c] = r;
            }
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float[] bands = ctx.Bands;
            EnsureColumnBounds(layout);

            for (int c = 0; c < Columns; c++)
            {
                int start = c * SpectrumAnalyzer.BandCount / Columns;
                int end = (c + 1) * SpectrumAnalyzer.BandCount / Columns;
                if (end <= start) end = start + 1;
                float max = 0f;
                for (int b = start; b < end && b < SpectrumAnalyzer.BandCount; b++)
                {
                    if (bands[b] > max) max = bands[b];
                }
                _levels[c] = max;
            }

            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                int effCol = ctx.Flip ? (Columns - 1 - col) : col;
                float raw = _levels[effCol];
                // 频谱柱从当前列实际存在的最底行开始，避免在底行缺键的列里"悬空"。
                int bottom = _columnBottom[col];
                int top = _columnTop[col];
                if (bottom < 0 || top == int.MaxValue)
                {
                    colors[i] = RgbColor.Black;
                    continue;
                }
                int span = bottom - top + 1;
                if (span < 1) span = 1;
                // 轻微感知曲线：低电平时优先只亮最底行，高电平再向上铺开。
                float level = raw <= 0.02f ? 0f : (float)Math.Pow(raw, 1.45f);

                LampPosition pos = layout.Lamps[i];
                float x = ctx.Flip ? 1f - (float)pos.XNorm : (float)pos.XNorm;
                float y = (float)pos.YNorm;
                // 连续二维配色：横向按频率、纵向按行。
                // 颜色只由键位和主题决定，避免预览与键盘刷新率不同造成瞬间色差；
                // 亮度仍随音频电平实时变化。
                float colorT = x + (y - 0.5f) * 0.30f;
                RgbColor bandColor = ctx.Theme.Get(colorT);
                float fill = level * span;
                float f = fill - (bottom - row);
                if (f > 0f)
                {
                    float brightness = 0.20f + 0.80f * Clamp01(f);
                    colors[i] = bandColor.Scale(brightness);
                }
                else
                {
                    colors[i] = bandColor.Scale(0.025f);
                }
            }
        }
    }

    public sealed class BassPulseEffect : EffectBase
    {
        public override string Id { get { return "bass_pulse"; } }
        public override string DisplayName { get { return "低音节拍"; } }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            float energy = Math.Max(ctx.Bass, ctx.Beat);
            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                int effCol = ctx.Flip ? (KeyboardLayout.ColumnCount - 1 - col) : col;

                float t = Mod1(effCol / 15f + row / 30f + ctx.AnimationTime * 0.10f);
                RgbColor c = ctx.Theme.Get(t);
                c = RgbColor.Lerp(c, RgbColor.White, ctx.Beat * 0.35f);
                float brightness = 0.08f + 0.92f * energy;
                colors[i] = c.Scale(brightness);
            }
        }
    }

    public sealed class ScreenMirrorEffect : EffectBase
    {
        private RgbColor[] _smoothed;
        private bool _populated;

        public override string Id { get { return "screen_mirror"; } }
        public override string DisplayName { get { return "屏幕镜像"; } }
        public override bool NeedsScreen { get { return true; } }

        public override void Reset()
        {
            _populated = false;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            if (_smoothed == null || _smoothed.Length != colors.Length)
            {
                _smoothed = new RgbColor[colors.Length];
                _populated = false;
            }

            float alpha = 0.25f + (1f - ctx.Smoothing) * 0.65f;
            KeyboardLayout layout = ctx.Layout;
            for (int i = 0; i < colors.Length; i++)
            {
                LampPosition pos = layout.Lamps[i];
                double x = ctx.Flip ? 1.0 - pos.XNorm : pos.XNorm;
                double y = pos.YNorm;
                RgbColor target = ctx.Screen.GetColorAt(x, y);
                if (!_populated)
                    _smoothed[i] = target;
                else
                    _smoothed[i] = RgbColor.Lerp(_smoothed[i], target, alpha);
                colors[i] = _smoothed[i];
            }
            _populated = true;
        }
    }

    public sealed class ScreenGlowEffect : EffectBase
    {
        private RgbColor _smoothed;
        private bool _populated;

        public override string Id { get { return "screen_glow"; } }
        public override string DisplayName { get { return "屏幕主色"; } }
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
                float alpha = 0.20f + (1f - ctx.Smoothing) * 0.55f;
                _smoothed = RgbColor.Lerp(_smoothed, ctx.Screen.AverageColor, alpha);
            }
            for (int i = 0; i < colors.Length; i++) colors[i] = _smoothed;
        }
    }

    public sealed class TypingRippleEffect : EffectBase
    {
        private sealed class Ripple
        {
            public float StartAnimationTime;
            public float CenterX;
            public int CenterRow;
            public byte Usage;
            public float FadeDuration;
            public bool ReleaseFade;
            public RgbColor Color;
        }

        private readonly GlobalKeyWatcher _watcher = new GlobalKeyWatcher();
        private readonly List<Ripple> _ripples = new List<Ripple>();
        private readonly List<byte> _newUsages = new List<byte>();
        private float _localAnimationTime;
        private const int MaxRipples = 12;
        private const float NormalFadeSeconds = 1.6f;
        private const float ReleaseFadeSeconds = 0.30f;

        public override string Id { get { return "typing_ripple"; } }
        public override string DisplayName { get { return "打字涟漪"; } }

        public override void Reset()
        {
            _ripples.Clear();
            _localAnimationTime = 0f;
            _watcher.Reset();
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;

            // 速度滑块拉满时，2.4x 的动画速度会让涟漪瞬间扫过键盘、多个涟漪叠成一片。
            // 打字涟漪单独把动画速度限制在 1.5x，保留速度调节，但最高速时仍然可读。
            _localAnimationTime += ctx.DeltaTime * Math.Min(ctx.Speed, 1.5f);

            _newUsages.Clear();
            _watcher.PollNewPresses(_newUsages);
            for (int i = 0; i < _newUsages.Count; i++)
            {
                int led = layout.FindLedByUsage(_newUsages[i]);
                if (led < 0) continue;
                // 每次按下（包括按住时后台线程每 160ms 的重复事件）都生成一个新涟漪，
                // 这样按住一个键会持续产生向外扩散的波纹；颜色叠层在渲染时按最强层混合，不会发白。
                Ripple r = new Ripple();
                r.StartAnimationTime = _localAnimationTime;
                r.Usage = _newUsages[i];
                r.FadeDuration = NormalFadeSeconds;
                LampPosition center = layout.Lamps[led];
                r.CenterX = (float)center.XNorm;
                r.CenterRow = layout.RowOfLed[led];
                RgbColor themeColor = ctx.Theme.Get(r.CenterX);
                r.Color = RgbColor.Lerp(themeColor, RgbColor.White, 0.30f);
                _ripples.Add(r);
                if (_ripples.Count > MaxRipples)
                    _ripples.RemoveAt(0);
            }

            // 松开按键后，把该键的涟漪快速淡出；按住时仍保持正常的持续扩散。
            for (int i = _ripples.Count - 1; i >= 0; i--)
            {
                Ripple ripple = _ripples[i];
                float age = _localAnimationTime - ripple.StartAnimationTime;
                if (!ripple.ReleaseFade && !GlobalKeyPoller.IsUsageHeld(ripple.Usage))
                {
                    ripple.ReleaseFade = true;
                    ripple.FadeDuration = age + ReleaseFadeSeconds;
                }
                if (age > ripple.FadeDuration)
                    _ripples.RemoveAt(i);
            }

            for (int i = 0; i < colors.Length; i++)
            {
                int row = layout.RowOfLed[i];
                float x = (float)layout.Lamps[i].XNorm;

                // 打字涟漪保留极暗的均匀底纹。底纹不再按行列做彩虹渐变，
                // 这样没被按到的键不会像“随机亮灯”，视觉焦点会落在按键产生的涟漪上。
                RgbColor color = ctx.Theme.Primary.Scale(0.018f);
                float bestAmount = 0f;
                RgbColor bestColor = RgbColor.Black;

                for (int r = 0; r < _ripples.Count; r++)
                {
                    Ripple ripple = _ripples[r];
                    float age = _localAnimationTime - ripple.StartAnimationTime;
                    if (age < 0f) continue;
                    float radius = age * 10.0f;
                    float fade = Clamp01(1f - age / ripple.FadeDuration);

                    // 横向用真实物理 X，纵向按行等距。
                    // 键盘底部三行 LED 的物理 Y 间距较紧，直接用原始 Y 会让涟漪中心看起来被抬高；
                    // 纵向按行等距可保证从按下的实际那一行开始均匀扩散。
                    float dx = (x - ripple.CenterX) * (KeyboardLayout.ColumnCount - 1);
                    float dy = row - ripple.CenterRow;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float delta = dist - radius;
                    float width = 1.0f;
                    float g = (float)Math.Exp(-(delta * delta) / (width * width)) * fade;

                    // 被按下的键保留到涟漪结束的中心亮点，让最亮处明确跟随按下的键。
                    float core = (float)Math.Exp(-(dist * dist) / (0.65f * 0.65f)) * fade;

                    // 在波前以内补一层从按键向外衰减的柔和填充，避免波前与按键之间出现“断开”的黑带。
                    float fill = 0f;
                    if (radius > 0.01f && dist < radius)
                        fill = 0.55f * fade * (1f - dist / radius);

                    // 官方 LampArray 波浪示例里波峰接近全亮度；这里把波前和内部填充的
                    // 权重提高，按住时按键周围的涟漪才明显，同时仍按最强层混合不让 RGB 叠白。
                    float amount = g * 0.90f + core + fill;
                    // 多个涟漪重叠时取最强的那一个，而不是把 RGB 直接相加；
                    // 这样快速输入不会把主题色叠成灰白色。
                    if (amount > bestAmount)
                    {
                        bestAmount = amount;
                        bestColor = ripple.Color;
                    }
                }
                if (bestAmount > 0.004f)
                {
                    if (bestAmount > 1f) bestAmount = 1f;
                    color = RgbColor.Add(color, bestColor.Scale(bestAmount));
                }
                colors[i] = color;
            }
        }
    }

    public sealed class CustomTextEffect : EffectBase
    {
        private const int GlyphWidth = 3;
        private const int GlyphHeight = 5;
        private const int GlyphAdvance = 4;
        private readonly Dictionary<char, string> _glyphs = CreateGlyphs();

        public override string Id { get { return "custom_text"; } }
        public override string DisplayName { get { return "自定义文字"; } }

        private static Dictionary<char, string> CreateGlyphs()
        {
            Dictionary<char, string> g = new Dictionary<char, string>();
            g[' '] = "000000000000000";
            g['A'] = "010101111101101";
            g['B'] = "110101110101110";
            g['C'] = "011100100100011";
            g['D'] = "110101101101110";
            g['E'] = "111100110100111";
            g['F'] = "111100110100100";
            g['G'] = "011100101101011";
            g['H'] = "101101111101101";
            g['I'] = "111010010010111";
            g['J'] = "001001001101010";
            g['K'] = "101101110101101";
            g['L'] = "100100100100111";
            g['M'] = "101111111101101";
            g['N'] = "101111111111101";
            g['O'] = "010101101101010";
            g['P'] = "110101110100100";
            g['Q'] = "010101101111011";
            g['R'] = "110101110101101";
            g['S'] = "011100010001110";
            g['T'] = "111010010010010";
            g['U'] = "101101101101111";
            g['V'] = "101101101101010";
            g['W'] = "101101101111101";
            g['X'] = "101101010101101";
            g['Y'] = "101101010010010";
            g['Z'] = "111001010100111";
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
            g['!'] = "010010010000010";
            g['?'] = "110001010000010";
            g['.'] = "000000000000010";
            g[','] = "000000000010100";
            g[':'] = "000010000010000";
            g[';'] = "000010000010100";
            g['-'] = "000000111000000";
            g['_'] = "000000000000111";
            g['/'] = "001001010100100";
            g['\\'] = "100100010001001";
            g['\''] = "010010000000000";
            g['"'] = "101101000000000";
            g['+'] = "000010111010000";
            g['='] = "000111000111000";
            g['('] = "010100100100010";
            g[')'] = "010001001001010";
            g['['] = "110100100100110";
            g[']'] = "011001001001011";
            g['<'] = "001010100010001";
            g['>'] = "100010001010100";
            g['#'] = "101111101111101";
            g['*'] = "000101010101000";
            g['%'] = "101001010100101";
            g['@'] = "010101111100011";
            g['&'] = "110101110101011";
            g['$'] = "011110010011110";
            g['|'] = "010010010010010";
            g['^'] = "010101000000000";
            return g;
        }

        public override void Render(EffectContext ctx, RgbColor[] colors)
        {
            KeyboardLayout layout = ctx.Layout;
            string text = ctx.Text ?? string.Empty;
            if (text.Length > 64) text = text.Substring(0, 64);

            int visibleColumns = KeyboardLayout.ColumnCount;
            int contentWidth = text.Length > 0 ? (text.Length * GlyphAdvance - 1) : 0;
            RgbColor background = ctx.Theme.Primary.Scale(0.012f);

            int startColumn;
            if (contentWidth <= visibleColumns)
            {
                startColumn = contentWidth > 0 ? (visibleColumns - contentWidth) / 2 : visibleColumns;
            }
            else
            {
                // 首字符从键盘右侧进入，整体向左滚动；速度受动画速度滑块控制。
                int period = contentWidth + visibleColumns;
                int offset = (int)Math.Floor(ctx.AnimationTime * 6.0f) % period;
                startColumn = visibleColumns - offset;
            }

            for (int i = 0; i < colors.Length; i++)
            {
                int col = layout.ColumnOfLed[i];
                int row = layout.RowOfLed[i];
                RgbColor c = background;
                if (row >= 0 && row < GlyphHeight && col >= 0 && col < visibleColumns && contentWidth > 0)
                {
                    int sourceX = col - startColumn;
                    if (sourceX >= 0 && sourceX < contentWidth)
                    {
                        int charIndex = sourceX / GlyphAdvance;
                        int glyphCol = sourceX % GlyphAdvance;
                        if (glyphCol < GlyphWidth && charIndex < text.Length)
                        {
                            char ch = char.ToUpperInvariant(text[charIndex]);
                            string glyph;
                            if (!_glyphs.TryGetValue(ch, out glyph))
                                glyph = _glyphs['?'];
                            if (glyph[row * GlyphWidth + glyphCol] == '1')
                                c = ctx.Theme.Get(col / (float)(visibleColumns - 1));
                        }
                    }
                }
                colors[i] = c;
            }
        }
    }

    public static class EffectRegistry
    {
        public const string DefaultId = "audio_spectrum";

        public static readonly IEffect[] All = new IEffect[]
        {
            new AudioSpectrumEffect(),
            new BassPulseEffect(),
            new RainbowWaveEffect(),
            new BreathingEffect(),
            new StaticEffect(),
            new ScreenMirrorEffect(),
            new ScreenGlowEffect(),
            new TypingRippleEffect(),
            new CustomTextEffect(),
            new HorizontalWaveEffect(),
            new VerticalWaveEffect(),
            new DiagonalWaveEffect(),
            new RadialWaveEffect(),
            new ConvergeWaveEffect(),
            new RiverEffect(),
            new AudioPulseEffect(),
            new AudioRippleEffect(),
            new AudioWaveEffect(),
            new AudioBeatHueEffect(),
            new AudioVuEffect(),
            new AudioSpectrumCenterEffect(),
            new KeySparkEffect(),
            new KeyColumnEffect(),
            new KeyHeatmapEffect(),
            new FireEffect(),
            new AuroraEffect(),
            new PlasmaEffect(),
            new MatrixRainEffect(),
            new StarfieldEffect(),
            new ShootingStarEffect(),
            new CheckerEffect(),
            new ScanlineEffect(),
            new SnakeEffect(),
            new HeartbeatEffect(),
            new ColorCycleEffect(),
            new SpiralEffect(),
            new SparkleEffect(),
            new ClockEffect(),
            new ScreenEdgeEffect(),
            new ScreenAmbientEffect(),
            new WaveInterferenceEffect(),
            new DnaHelixEffect(),
            new ColorSweepEffect(),
            new BreathWaveEffect(),
            new AudioTypingEffect(),
            new PinwheelEffect(),
            new VortexEffect(),
            new RadarEffect(),
            new CrossBeamEffect(),
            new MoireEffect(),
            new RippleRainEffect(),
            new WaterRippleEffect(),
            new CloudDriftEffect(),
            new FringeEffect(),
            new DiagonalSweepEffect(),
            new SnowEffect(),
            new LightningEffect(),
            new RowChaseEffect(),
            new ColumnChaseEffect(),
            new KeyChaseEffect(),
            new SerpentineEffect(),
            new ChaseReverseEffect(),
            new PhaseBreathEffect(),
            new PixelFlickerEffect(),
            new NeonSignEffect(),
            new EcgEffect(),
            new ColorBlocksEffect(),
            new SpectrumWaterfallEffect(),
            new SpectrumMirrorEffect(),
            new BassStrobeEffect(),
            new TrebleShimmerEffect(),
            new AudioTemperatureEffect(),
            new AudioSpiralEffect(),
            new BeatFlashEffect(),
            new StereoBalanceEffect(),
            new AudioHeatEffect(),
            new AudioInvertedSpectrumEffect(),
            new KeyBurstEffect(),
            new KeyTrailEffect(),
            new KeyHoldGlowEffect(),
            new KeyRowWaveEffect(),
            new KeyRainbowRingEffect(),
            new ScreenHueEffect(),
            new ScreenBlocksEffect(),
            new TextMarqueeEffect(),
            new DateTimeEffect(),
            new OffEffect()
        };

        public static IEffect Find(string id)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Id == id) return All[i];
            }
            return All[0];
        }
    }
}
