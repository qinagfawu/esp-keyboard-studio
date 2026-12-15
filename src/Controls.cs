using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace EspKeyboardStudio
{
    public sealed class KeyboardPreviewControl : Control
    {
        private KeyboardLayout _layout;
        private readonly RgbColor[] _colors = new RgbColor[KeyboardLayout.ExpectedLampCount];
        private GraphicsPath[] _basePaths;
        private GraphicsPath[] _innerPaths;
        private KeyboardLayout _pathLayout;
        private Size _pathSize;
        private readonly SolidBrush _baseBrush = new SolidBrush(Color.FromArgb(30, 41, 59));
        private readonly SolidBrush _colorBrush = new SolidBrush(Color.White);

        public KeyboardPreviewControl()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(9, 13, 24);
            TabStop = false;
        }

        public void SetFrame(KeyboardLayout layout, RgbColor[] colors)
        {
            _layout = layout;
            if (colors != null)
                Array.Copy(colors, _colors, Math.Min(colors.Length, _colors.Length));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            if (_layout == null)
            {
                TextRenderer.DrawText(g, "等待连接 ESP-KeyBoard...", Font, ClientRectangle,
                    Color.FromArgb(120, 135, 160),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            EnsurePaths();
            int count = Math.Min(_layout.LedCount, _colors.Length);
            if (count <= 0 || _basePaths == null || _innerPaths == null)
                return;

            for (int i = 0; i < count; i++)
            {
                RgbColor c = _colors[i];
                g.FillPath(_baseBrush, _basePaths[i]);
                _colorBrush.Color = Color.FromArgb(c.R, c.G, c.B);
                g.FillPath(_colorBrush, _innerPaths[i]);
            }
        }

        private void EnsurePaths()
        {
            int count = _layout != null ? Math.Min(_layout.LedCount, _colors.Length) : 0;
            if (count <= 0)
            {
                DisposePaths();
                return;
            }

            if (_basePaths != null && ReferenceEquals(_pathLayout, _layout) &&
                _pathSize == ClientSize && _basePaths.Length == count)
                return;

            DisposePaths();
            _pathLayout = _layout;
            _pathSize = ClientSize;
            _basePaths = new GraphicsPath[count];
            _innerPaths = new GraphicsPath[count];

            int margin = 10;
            float cellW = (ClientSize.Width - 2 * margin) / 16.0f;
            float cellH = (ClientSize.Height - 2 * margin) / 7.0f;
            float keyW = cellW * 0.86f;
            float keyH = cellH * 0.74f;
            if (keyW < 4f) keyW = 4f;
            if (keyH < 4f) keyH = 4f;
            float usableW = Math.Max(1f, ClientSize.Width - 2 * margin - keyW);
            float usableH = Math.Max(1f, ClientSize.Height - 2 * margin - keyH);

            for (int i = 0; i < count; i++)
            {
                LampPosition pos = _layout.Lamps[i];
                float cx = margin + keyW / 2f + (float)pos.XNorm * usableW;
                float cy = margin + keyH / 2f + (float)pos.YNorm * usableH;
                RectangleF rect = new RectangleF(cx - keyW / 2f, cy - keyH / 2f, keyW, keyH);
                _basePaths[i] = RoundedRect(rect, 3.0f);
                RectangleF inner = RectangleF.Inflate(rect, -1.2f, -1.2f);
                _innerPaths[i] = RoundedRect(inner, 2.2f);
            }
        }

        private void DisposePaths()
        {
            if (_basePaths != null)
            {
                for (int i = 0; i < _basePaths.Length; i++)
                    if (_basePaths[i] != null) _basePaths[i].Dispose();
                _basePaths = null;
            }
            if (_innerPaths != null)
            {
                for (int i = 0; i < _innerPaths.Length; i++)
                    if (_innerPaths[i] != null) _innerPaths[i].Dispose();
                _innerPaths = null;
            }
            _pathLayout = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposePaths();
                _baseBrush.Dispose();
                _colorBrush.Dispose();
            }
            base.Dispose(disposing);
        }

        private static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }

    public sealed class SpectrumPreviewControl : Control
    {
        private readonly float[] _bands = new float[SpectrumAnalyzer.BandCount];
        private readonly SolidBrush _barBrush = new SolidBrush(Color.White);
        private Theme _theme;

        public SpectrumPreviewControl()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(9, 13, 24);
            TabStop = false;
        }

        public void SetBands(float[] bands)
        {
            if (bands != null)
                Array.Copy(bands, _bands, Math.Min(bands.Length, _bands.Length));
            Invalidate();
        }

        public void SetTheme(Theme theme)
        {
            if (ReferenceEquals(_theme, theme)) return;
            _theme = theme;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.None;

            int margin = 8;
            int bottom = ClientSize.Height - margin;
            int height = ClientSize.Height - 2 * margin;
            int width = ClientSize.Width - 2 * margin;
            int bars = _bands.Length;
            float gap = 2f;
            float barW = (width - (bars - 1) * gap) / bars;
            if (barW <= 0f) return;

            for (int i = 0; i < bars; i++)
            {
                float value = _bands[i];
                if (value < 0f) value = 0f;
                if (value > 1f) value = 1f;
                float h = value * height;
                if (h < 1f && value > 0f) h = 1f;
                float x = margin + i * (barW + gap);
                RgbColor c = _theme != null
                    ? _theme.Get(i / (float)Math.Max(1, bars - 1))
                    : RgbColor.FromHsv(190f + 120f * i / bars, 0.9f, 1f);
                _barBrush.Color = Color.FromArgb(c.R, c.G, c.B);
                g.FillRectangle(_barBrush, x, bottom - h, barW, h);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _barBrush.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// 一个不可见但可获得键盘焦点的控件。用于把焦点从下拉框/按钮上移走，
    /// 避免测试打字涟漪时按空格/字母误触发界面控件；按键仍由后台轮询监听。
    /// </summary>
    public sealed class KeySinkControl : Control
    {
        public KeySinkControl()
        {
            SetStyle(ControlStyles.Selectable, true);
            SetStyle(ControlStyles.UserPaint, false);
            TabStop = false;
            Size = new Size(1, 1);
        }
    }
}
