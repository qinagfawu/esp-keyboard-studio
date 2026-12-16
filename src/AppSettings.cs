using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 可持久化设置。UI 线程和引擎线程共享时，约定以 lock(settings) 保护写入/快照读取。
    /// </summary>
    public sealed class AppSettings
    {
        public string EffectId = "audio_spectrum";
        public string ThemeId = "neon";
        public int Brightness = 75;
        public int Speed = 50;
        public int Sensitivity = 50;
        public int Smoothing = 60;
        public bool Flip = false;
        public bool MinimizeToTray = true;
        public bool StartWithWindows = false;
        public bool StartMinimized = false;
        public RgbColor Custom = new RgbColor(255, 120, 40);
        public string Text = "HELLO";

        public static string GetSettingsDirectory()
        {
            // 正式 MSIX 安装在 WindowsApps 下，安装目录是只读的；
            // 因此设置统一放到 %LOCALAPPDATA%\EspKeyboardStudio。
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local))
                return Path.Combine(local, "EspKeyboardStudio");
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
        }

        public static string GetDefaultPath()
        {
            string path = Path.Combine(GetSettingsDirectory(), "settings.ini");
            if (!File.Exists(path))
            {
                // 从旧的稀疏包/开发运行方式迁移：设置以前保存在应用目录的 data 下。
                string legacy = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "settings.ini");
                if (File.Exists(legacy))
                {
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        File.Copy(legacy, path);
                    }
                    catch
                    {
                    }
                }
            }
            return path;
        }

        public static AppSettings Load(string path)
        {
            AppSettings s = new AppSettings();
            try
            {
                if (File.Exists(path))
                {
                    string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
                            continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string value = line.Substring(eq + 1).Trim();
                        switch (key.ToLowerInvariant())
                        {
                            case "effect": s.EffectId = value; break;
                            case "theme": s.ThemeId = value; break;
                            case "brightness": s.Brightness = ParseInt(value, s.Brightness); break;
                            case "speed": s.Speed = ParseInt(value, s.Speed); break;
                            case "sensitivity": s.Sensitivity = ParseInt(value, s.Sensitivity); break;
                            case "smoothing": s.Smoothing = ParseInt(value, s.Smoothing); break;
                            case "flip": s.Flip = ParseBool(value, s.Flip); break;
                            case "minimizetotray": s.MinimizeToTray = ParseBool(value, s.MinimizeToTray); break;
                            case "startwithwindows": s.StartWithWindows = ParseBool(value, s.StartWithWindows); break;
                            case "startminimized": s.StartMinimized = ParseBool(value, s.StartMinimized); break;
                            case "customr": s.Custom.R = ParseByte(value, s.Custom.R); break;
                            case "customg": s.Custom.G = ParseByte(value, s.Custom.G); break;
                            case "customb": s.Custom.B = ParseByte(value, s.Custom.B); break;
                            case "text": s.Text = value; break;
                        }
                    }
                }
            }
            catch
            {
            }
            s.Clamp();
            return s;
        }

        public void Save(string path)
        {
            lock (this)
            {
                try
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("# ESP-KeyBoard Studio settings");
                    sb.AppendLine("effect=" + (EffectId ?? string.Empty));
                    sb.AppendLine("theme=" + (ThemeId ?? string.Empty));
                    sb.AppendLine("brightness=" + Brightness.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("speed=" + Speed.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("sensitivity=" + Sensitivity.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("smoothing=" + Smoothing.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("flip=" + (Flip ? "1" : "0"));
                    sb.AppendLine("minimizetotray=" + (MinimizeToTray ? "1" : "0"));
                    sb.AppendLine("startwithwindows=" + (StartWithWindows ? "1" : "0"));
                    sb.AppendLine("startminimized=" + (StartMinimized ? "1" : "0"));
                    sb.AppendLine("customr=" + Custom.R.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("customg=" + Custom.G.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("customb=" + Custom.B.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("text=" + (Text ?? string.Empty));
                    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                }
                catch (Exception ex)
                {
                    try
                    {
                        File.AppendAllText(Path.Combine(GetSettingsDirectory(), "settings-error.log"),
                            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + ex.ToString() + Environment.NewLine);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void Clamp()
        {
            if (Brightness < 0) Brightness = 0; if (Brightness > 100) Brightness = 100;
            if (Speed < 0) Speed = 0; if (Speed > 100) Speed = 100;
            if (Sensitivity < 0) Sensitivity = 0; if (Sensitivity > 100) Sensitivity = 100;
            if (Smoothing < 0) Smoothing = 0; if (Smoothing > 100) Smoothing = 100;
            if (string.IsNullOrEmpty(EffectId)) EffectId = "audio_spectrum";
            if (string.IsNullOrEmpty(ThemeId)) ThemeId = "neon";
            if (Text == null) Text = string.Empty;
            if (Text.Length > 64) Text = Text.Substring(0, 64);
        }

        private static int ParseInt(string value, int fallback)
        {
            int result;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
                return result;
            return fallback;
        }

        private static byte ParseByte(string value, byte fallback)
        {
            int result;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
            {
                if (result < 0) result = 0;
                if (result > 255) result = 255;
                return (byte)result;
            }
            return fallback;
        }

        private static bool ParseBool(string value, bool fallback)
        {
            if (value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (value == "0" || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }
    }
}
