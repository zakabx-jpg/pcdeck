using System;
using System.Drawing;

namespace PcDeck
{
    public class ThemePalette
    {
        public string Id;
        public string Name;
        public Color Bg, Card, CardHi, Field, Sheet, LogBg, TileHi, TileLo, Popup, Dim;
        public Color Text, Text2, Muted;
        public Color Accent, Accent2, AccentLight, AccentMid, OnAccent;
        public Color Lime, Amber, Danger;
        public Color LogText, Line, Line2, Glow, Bright;
        public string Shape;
        public string Backdrop;
        public string Font;
        public float FontScale;
    }

    public static class Themes
    {
        public const string DefaultId = "cyan";

        public static readonly ThemePalette[] All = new ThemePalette[]
        {
            new ThemePalette
            {
                Id = "cyan", Name = "Кибер",
                Bg = Color.FromArgb(5, 7, 10), Card = Color.FromArgb(13, 17, 22), CardHi = Color.FromArgb(17, 22, 29),
                Field = Color.FromArgb(11, 15, 20), Sheet = Color.FromArgb(8, 11, 15), LogBg = Color.FromArgb(6, 9, 13),
                TileHi = Color.FromArgb(16, 21, 27), TileLo = Color.FromArgb(10, 13, 17), Popup = Color.FromArgb(14, 18, 23), Dim = Color.FromArgb(58, 68, 80),
                Text = Color.FromArgb(243, 246, 248), Text2 = Color.FromArgb(152, 163, 175), Muted = Color.FromArgb(95, 107, 119),
                Accent = Color.FromArgb(106, 211, 255), Accent2 = Color.FromArgb(46, 159, 230),
                AccentLight = Color.FromArgb(143, 226, 255), AccentMid = Color.FromArgb(86, 195, 246), OnAccent = Color.FromArgb(4, 18, 28),
                Lime = Color.FromArgb(168, 240, 106), Amber = Color.FromArgb(255, 194, 102), Danger = Color.FromArgb(255, 107, 107),
                LogText = Color.FromArgb(170, 182, 194), Line = Color.FromArgb(19, 255, 255, 255), Line2 = Color.FromArgb(36, 255, 255, 255),
                Glow = Color.FromArgb(64, 160, 255), Bright = Color.FromArgb(246, 250, 255), Shape = "round", Backdrop = "dots", Font = "Consolas", FontScale = 1.00f
            },
            new ThemePalette
            {
                Id = "marathon", Name = "Marathon",
                Bg = Color.FromArgb(5, 8, 5), Card = Color.FromArgb(10, 18, 11), CardHi = Color.FromArgb(14, 24, 15),
                Field = Color.FromArgb(7, 16, 8), Sheet = Color.FromArgb(6, 12, 7), LogBg = Color.FromArgb(5, 10, 6),
                TileHi = Color.FromArgb(11, 21, 12), TileLo = Color.FromArgb(7, 16, 9), Popup = Color.FromArgb(11, 21, 13), Dim = Color.FromArgb(50, 66, 50),
                Text = Color.FromArgb(237, 246, 228), Text2 = Color.FromArgb(147, 169, 142), Muted = Color.FromArgb(94, 113, 92),
                Accent = Color.FromArgb(194, 254, 11), Accent2 = Color.FromArgb(116, 176, 8),
                AccentLight = Color.FromArgb(214, 254, 89), AccentMid = Color.FromArgb(168, 228, 10), OnAccent = Color.FromArgb(17, 26, 0),
                Lime = Color.FromArgb(168, 240, 106), Amber = Color.FromArgb(255, 194, 102), Danger = Color.FromArgb(255, 107, 107),
                LogText = Color.FromArgb(166, 186, 152), Line = Color.FromArgb(19, 255, 255, 255), Line2 = Color.FromArgb(36, 255, 255, 255),
                Glow = Color.FromArgb(150, 220, 40), Bright = Color.FromArgb(242, 255, 217), Shape = "chamfer", Backdrop = "scan", Font = "Bahnschrift", FontScale = 1.10f
            },
            new ThemePalette
            {
                Id = "amber", Name = "Янтарь",
                Bg = Color.FromArgb(10, 7, 5), Card = Color.FromArgb(18, 14, 10), CardHi = Color.FromArgb(23, 18, 13),
                Field = Color.FromArgb(14, 11, 7), Sheet = Color.FromArgb(11, 8, 5), LogBg = Color.FromArgb(12, 9, 6),
                TileHi = Color.FromArgb(22, 17, 12), TileLo = Color.FromArgb(12, 9, 6), Popup = Color.FromArgb(24, 19, 14), Dim = Color.FromArgb(74, 64, 52),
                Text = Color.FromArgb(250, 243, 232), Text2 = Color.FromArgb(179, 164, 143), Muted = Color.FromArgb(122, 108, 88),
                Accent = Color.FromArgb(255, 180, 84), Accent2 = Color.FromArgb(217, 123, 26),
                AccentLight = Color.FromArgb(255, 204, 139), AccentMid = Color.FromArgb(242, 161, 65), OnAccent = Color.FromArgb(28, 15, 2),
                Lime = Color.FromArgb(168, 240, 106), Amber = Color.FromArgb(255, 194, 102), Danger = Color.FromArgb(255, 107, 107),
                LogText = Color.FromArgb(194, 182, 164), Line = Color.FromArgb(19, 255, 255, 255), Line2 = Color.FromArgb(36, 255, 255, 255),
                Glow = Color.FromArgb(255, 150, 60), Bright = Color.FromArgb(255, 246, 230), Shape = "pill", Backdrop = "crt", Font = "Georgia", FontScale = 1.08f
            },
            new ThemePalette
            {
                Id = "violet", Name = "Неон",
                Bg = Color.FromArgb(7, 5, 14), Card = Color.FromArgb(14, 11, 24), CardHi = Color.FromArgb(19, 16, 31),
                Field = Color.FromArgb(11, 9, 20), Sheet = Color.FromArgb(8, 6, 17), LogBg = Color.FromArgb(9, 7, 19),
                TileHi = Color.FromArgb(18, 15, 30), TileLo = Color.FromArgb(9, 7, 18), Popup = Color.FromArgb(20, 17, 32), Dim = Color.FromArgb(69, 60, 82),
                Text = Color.FromArgb(243, 238, 250), Text2 = Color.FromArgb(167, 155, 184), Muted = Color.FromArgb(110, 99, 128),
                Accent = Color.FromArgb(192, 139, 255), Accent2 = Color.FromArgb(139, 77, 224),
                AccentLight = Color.FromArgb(212, 176, 255), AccentMid = Color.FromArgb(175, 119, 245), OnAccent = Color.FromArgb(18, 6, 34),
                Lime = Color.FromArgb(168, 240, 106), Amber = Color.FromArgb(255, 194, 102), Danger = Color.FromArgb(255, 107, 107),
                LogText = Color.FromArgb(182, 172, 198), Line = Color.FromArgb(19, 255, 255, 255), Line2 = Color.FromArgb(36, 255, 255, 255),
                Glow = Color.FromArgb(150, 100, 255), Bright = Color.FromArgb(245, 238, 255), Shape = "tube", Backdrop = "grid", Font = "Segoe UI", FontScale = 1.00f
            },
            new ThemePalette
            {
                Id = "crimson", Name = "Рубин",
                Bg = Color.FromArgb(12, 5, 7), Card = Color.FromArgb(20, 10, 13), CardHi = Color.FromArgb(26, 13, 17),
                Field = Color.FromArgb(16, 8, 10), Sheet = Color.FromArgb(13, 6, 8), LogBg = Color.FromArgb(14, 7, 9),
                TileHi = Color.FromArgb(24, 12, 16), TileLo = Color.FromArgb(14, 7, 10), Popup = Color.FromArgb(27, 14, 18), Dim = Color.FromArgb(77, 58, 64),
                Text = Color.FromArgb(251, 240, 242), Text2 = Color.FromArgb(183, 154, 161), Muted = Color.FromArgb(126, 98, 104),
                Accent = Color.FromArgb(255, 92, 126), Accent2 = Color.FromArgb(214, 48, 90),
                AccentLight = Color.FromArgb(255, 144, 167), AccentMid = Color.FromArgb(241, 77, 114), OnAccent = Color.FromArgb(30, 4, 11),
                Lime = Color.FromArgb(168, 240, 106), Amber = Color.FromArgb(255, 194, 102), Danger = Color.FromArgb(255, 107, 107),
                LogText = Color.FromArgb(198, 172, 178), Line = Color.FromArgb(19, 255, 255, 255), Line2 = Color.FromArgb(36, 255, 255, 255),
                Glow = Color.FromArgb(255, 70, 110), Bright = Color.FromArgb(255, 238, 242), Shape = "oct", Backdrop = "embers", Font = "Arial Black", FontScale = 0.95f
            }
        };

        private static ThemePalette current = All[0];

        public static ThemePalette Current
        {
            get { return current; }
        }

        public static string CurrentId
        {
            get { return current.Id; }
        }

        public static ThemePalette Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string key = id.Trim().ToLowerInvariant();
            foreach (ThemePalette p in All)
            {
                if (p.Id == key) return p;
            }
            return null;
        }

        public static ThemePalette Normalize(string id)
        {
            ThemePalette p = Find(id);
            return p != null ? p : All[0];
        }

        public static void Apply(string id)
        {
            current = Normalize(id);
            Theme.Use(current);
        }
    }
}
