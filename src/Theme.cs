using System;
using System.Collections.Generic;

namespace EspKeyboardStudio
{
    public sealed class Theme
    {
        private readonly RgbColor[] _stops;
        private readonly bool _rainbow;
        private readonly RgbColor _primary;

        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public bool IsRainbow { get { return _rainbow; } }
        public RgbColor Primary { get { return _primary; } }

        public Theme(string id, string displayName, RgbColor[] stops, bool rainbow, RgbColor primary)
        {
            Id = id;
            DisplayName = displayName;
            _stops = stops;
            _rainbow = rainbow;
            _primary = primary;
        }

        public RgbColor Get(float t)
        {
            if (_rainbow)
            {
                t = t - (float)Math.Floor(t);
                return RgbColor.FromHsv(t * 360f, 1f, 1f);
            }
            if (_stops == null || _stops.Length == 0) return RgbColor.Black;
            if (_stops.Length == 1) return _stops[0];

            t = t - (float)Math.Floor(t);
            float pos = t * _stops.Length;
            int idx = (int)Math.Floor(pos);
            if (idx >= _stops.Length) idx = _stops.Length - 1;
            int next = (idx + 1) % _stops.Length;
            float frac = pos - idx;
            return RgbColor.Lerp(_stops[idx], _stops[next], frac);
        }
    }

    public static class Themes
    {
        public static readonly Theme[] All = new Theme[]
        {
            new Theme("neon", "霓虹", new RgbColor[] { new RgbColor(0, 255, 255), new RgbColor(0, 110, 255), new RgbColor(255, 0, 220), new RgbColor(255, 40, 120) }, false, new RgbColor(0, 200, 255)),
            new Theme("fire", "火焰", new RgbColor[] { new RgbColor(255, 0, 0), new RgbColor(255, 80, 0), new RgbColor(255, 190, 0), new RgbColor(255, 240, 180) }, false, new RgbColor(255, 110, 0)),
            new Theme("ice", "寒冰", new RgbColor[] { new RgbColor(0, 30, 120), new RgbColor(0, 130, 255), new RgbColor(120, 230, 255), new RgbColor(230, 250, 255) }, false, new RgbColor(0, 180, 255)),
            new Theme("sunset", "日落", new RgbColor[] { new RgbColor(90, 0, 160), new RgbColor(255, 0, 140), new RgbColor(255, 100, 20), new RgbColor(255, 220, 80) }, false, new RgbColor(255, 80, 140)),
            new Theme("forest", "森林", new RgbColor[] { new RgbColor(0, 70, 20), new RgbColor(0, 180, 60), new RgbColor(190, 255, 80), new RgbColor(240, 255, 210) }, false, new RgbColor(70, 230, 80)),
            new Theme("rainbow", "彩虹", new RgbColor[0], true, new RgbColor(255, 80, 200)),
            new Theme("mono", "纯白", new RgbColor[] { new RgbColor(255, 255, 255) }, false, new RgbColor(255, 255, 255)),
            new Theme("custom", "自定义", new RgbColor[] { new RgbColor(255, 255, 255) }, false, new RgbColor(255, 255, 255))
        };

        public static Theme Find(string id, RgbColor custom)
        {
            if (string.IsNullOrEmpty(id)) id = "neon";
            if (id == "custom")
            {
                return new Theme("custom", "自定义", new RgbColor[] { custom }, false, custom);
            }
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Id == id) return All[i];
            }
            return All[0];
        }

        public static Theme Find(string id)
        {
            return Find(id, new RgbColor(255, 255, 255));
        }

        public static string[] Ids
        {
            get
            {
                string[] ids = new string[All.Length];
                for (int i = 0; i < All.Length; i++) ids[i] = All[i].Id;
                return ids;
            }
        }
    }
}
