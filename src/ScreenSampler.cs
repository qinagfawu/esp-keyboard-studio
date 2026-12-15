using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 用 GDI StretchBlt 把主屏抓成 96x54 的小图，供“屏幕镜像/屏幕主色”效果采样。
    /// 只在需要屏幕效果时被引擎线程调用。
    /// </summary>
    public sealed class ScreenSampler : IDisposable
    {
        private const int ThumbWidth = 96;
        private const int ThumbHeight = 54;
        private const int HALFTONE = 4;
        private const uint SRCCOPY = 0x00CC0020;

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("gdi32.dll")]
        private static extern int SetStretchBltMode(IntPtr hdc, int mode);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool StretchBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
            IntPtr hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, uint rop);

        private Bitmap _thumb;
        private long _lastCaptureTicks;
        private RgbColor _average;
        private string _lastError;
        private int _screenWidth;
        private int _screenHeight;

        public string LastError { get { return _lastError; } }
        public RgbColor AverageColor { get { return _average; } }
        public int CaptureIntervalMilliseconds = 150;

        public ScreenSampler()
        {
            _thumb = new Bitmap(ThumbWidth, ThumbHeight, PixelFormat.Format32bppArgb);
            _screenWidth = GetSystemMetrics(0);
            _screenHeight = GetSystemMetrics(1);
            if (_screenWidth <= 0 || _screenHeight <= 0)
            {
                _screenWidth = Math.Max(1, System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width);
                _screenHeight = Math.Max(1, System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height);
            }
        }

        public bool Update()
        {
            long now = Environment.TickCount;
            if (_lastCaptureTicks != 0 && (now - _lastCaptureTicks) < CaptureIntervalMilliseconds)
                return false;

            _lastCaptureTicks = now;
            try
            {
                using (Graphics g = Graphics.FromImage(_thumb))
                {
                    IntPtr destHdc = g.GetHdc();
                    IntPtr srcHdc = GetDC(IntPtr.Zero);
                    try
                    {
                        SetStretchBltMode(destHdc, HALFTONE);
                        if (!StretchBlt(destHdc, 0, 0, ThumbWidth, ThumbHeight, srcHdc, 0, 0, _screenWidth, _screenHeight, SRCCOPY))
                        {
                            _lastError = "StretchBlt 抓屏失败";
                            return false;
                        }
                    }
                    finally
                    {
                        ReleaseDC(IntPtr.Zero, srcHdc);
                        g.ReleaseHdc(destHdc);
                    }
                }
                _lastError = null;
                RefreshAverage();
                return true;
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                return false;
            }
        }

        public RgbColor GetColorAt(double xNorm, double yNorm)
        {
            if (xNorm < 0) xNorm = 0;
            if (xNorm > 1) xNorm = 1;
            if (yNorm < 0) yNorm = 0;
            if (yNorm > 1) yNorm = 1;

            int x = (int)Math.Round(xNorm * (ThumbWidth - 1));
            int y = (int)Math.Round(yNorm * (ThumbHeight - 1));
            try
            {
                Color c = _thumb.GetPixel(x, y);
                return new RgbColor(c.R, c.G, c.B);
            }
            catch
            {
                return RgbColor.Black;
            }
        }

        private void RefreshAverage()
        {
            long r = 0, g = 0, b = 0;
            int count = 0;
            for (int y = 0; y < ThumbHeight; y += 4)
            {
                for (int x = 0; x < ThumbWidth; x += 4)
                {
                    Color c = _thumb.GetPixel(x, y);
                    r += c.R;
                    g += c.G;
                    b += c.B;
                    count++;
                }
            }
            if (count == 0)
            {
                _average = RgbColor.Black;
                return;
            }
            _average = new RgbColor((byte)(r / count), (byte)(g / count), (byte)(b / count));
        }

        public void Dispose()
        {
            if (_thumb != null)
            {
                _thumb.Dispose();
                _thumb = null;
            }
        }
    }
}
