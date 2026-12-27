using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace PcDeck
{
    public class ProgramItem
    {
        public string Id = "";
        public string Name = "";
        public string Path = "";
        public string Icon = "🚀";
        public int Color = unchecked((int)0xFF3B82F6);

        public override string ToString()
        {
            return Name;
        }
    }

    public static class ProgramsHelper
    {
        private static readonly int[] Palette = new int[]
        {
            unchecked((int)0xFF3B82F6), unchecked((int)0xFF7C3AED), unchecked((int)0xFFEC4899),
            unchecked((int)0xFFF97316), unchecked((int)0xFF10B981), unchecked((int)0xFF06B6D4),
            unchecked((int)0xFF8B5CF6), unchecked((int)0xFFEF4444), unchecked((int)0xFFF59E0B),
            unchecked((int)0xFF14B8A6), unchecked((int)0xFF6366F1), unchecked((int)0xFF64748B)
        };

        public static string NewId()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 12);
        }

        // Ярлык (.lnk) заменяем путём к самой программе, если его удалось узнать.
        public static string ResolveShortcut(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return path;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return path;
                object shell = Activator.CreateInstance(shellType);
                object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
                if (sc == null) return path;
                object target = sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null);
                string t = Convert.ToString(target);
                if (!string.IsNullOrEmpty(t) && File.Exists(t)) return t;
            }
            catch
            {
            }
            return path;
        }

        public static string DisplayName(string path)
        {
            string name = "";
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
                if (info != null)
                {
                    if (!string.IsNullOrEmpty(info.FileDescription)) name = info.FileDescription.Trim();
                    else if (!string.IsNullOrEmpty(info.ProductName)) name = info.ProductName.Trim();
                }
            }
            catch
            {
            }
            if (name.Length == 0) name = Path.GetFileNameWithoutExtension(path) ?? "";
            name = name.Trim();
            if (name.Length > 24) name = name.Substring(0, 23).TrimEnd() + "…";
            return name.Length > 0 ? name : "Программа";
        }

        public static string GuessIcon(string path, string name)
        {
            string s = ((Path.GetFileName(path) ?? "") + " " + (name ?? "")).ToLowerInvariant();
            if (Has(s, "telegram", "телеграм")) return "✈️";
            if (Has(s, "discord")) return "💬";
            if (Has(s, "steam", "epicgames", "battle.net", "gog")) return "🎮";
            if (Has(s, "chrome", "msedge", "edge", "firefox", "opera", "browser", "yandex", "brave")) return "🌐";
            if (Has(s, "spotify", "aimp", "music", "itunes", "vlc", "foobar")) return "🎵";
            if (Has(s, "obs", "bandicam", "fraps")) return "📸";
            if (Has(s, "explorer")) return "📁";
            if (Has(s, "notepad", "word", "writer")) return "📝";
            if (Has(s, "photoshop", "gimp", "paint", "krita", "figma", "blender")) return "🎨";
            if (Has(s, "cmd", "powershell", "pwsh", "terminal", "wt.exe")) return "⌨️";
            if (Has(s, "calc")) return "🧮";
            if (Has(s, "settings", "control")) return "⚙️";
            return "🚀";
        }

        private static bool Has(string haystack, params string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                if (haystack.IndexOf(needles[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        public static int GuessColor(string path)
        {
            uint h = 2166136261;
            foreach (char c in (Path.GetFileName(path) ?? "").ToLowerInvariant())
            {
                h ^= c;
                h *= 16777619;
            }
            return Palette[(int)(h % (uint)Palette.Length)];
        }

        public static ProgramItem CreateItem(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string real = path.Trim().Trim('"');
            try { real = Path.GetFullPath(real); } catch { }
            if (!File.Exists(real)) return null;
            ProgramItem item = new ProgramItem();
            item.Id = NewId();
            item.Path = real;
            item.Name = DisplayName(real);
            item.Icon = GuessIcon(real, item.Name);
            item.Color = GuessColor(real);
            return item;
        }

        public static Dictionary<string, object> ToClientButton(ProgramItem item)
        {
            Dictionary<string, object> b = new Dictionary<string, object>();
            b["id"] = "srv-" + item.Id;
            b["label"] = item.Name;
            b["icon"] = item.Icon;
            b["color"] = item.Color;
            b["specId"] = "run";
            b["action"] = "run";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["target"] = item.Path;
            if (item.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                p["window"] = Path.GetFileName(item.Path);
            }
            b["params"] = p;
            return b;
        }

        public static Dictionary<string, object> PowerButton(string id, string label, string icon, int color, string command)
        {
            Dictionary<string, object> b = new Dictionary<string, object>();
            b["id"] = id;
            b["label"] = label;
            b["icon"] = icon;
            b["color"] = color;
            b["specId"] = "power";
            b["action"] = "power";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p["command"] = command;
            b["params"] = p;
            return b;
        }

        public static List<Dictionary<string, object>> ClientButtons(List<ProgramItem> items)
        {
            List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
            if (items != null)
            {
                foreach (ProgramItem item in items)
                {
                    if (item == null) continue;
                    list.Add(ToClientButton(item));
                }
            }
            list.Add(PowerButton("sys-shutdown", "Выключить ПК", "⏻", unchecked((int)0xFFEF4444), "shutdown"));
            list.Add(PowerButton("sys-restart", "Перезагрузка", "🔄", unchecked((int)0xFFF59E0B), "restart"));
            list.Add(PowerButton("sys-sleep", "Спящий режим", "🌙", unchecked((int)0xFF6366F1), "sleep"));
            return list;
        }
    }
}
