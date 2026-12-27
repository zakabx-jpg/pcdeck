using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public class PendingNotes
    {
        public string Version = "";
        public string Body = "";
    }

    public static class WhatsNewStore
    {
        public const string FileName = "whatsnew.json";

        public static string PendingPath
        {
            get { return Path.Combine(ServerConfig.DataDir, FileName); }
        }

        public static void SavePending(string version, string body)
        {
            try
            {
                if (string.IsNullOrEmpty(version) || string.IsNullOrEmpty(body)) return;
                Dictionary<string, object> map = new Dictionary<string, object>();
                map["version"] = version;
                map["body"] = body;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                File.WriteAllText(PendingPath, ser.Serialize(map), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static PendingNotes ReadPending()
        {
            try
            {
                string path = PendingPath;
                if (!File.Exists(path)) return null;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> map = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
                if (map == null) return null;
                PendingNotes p = new PendingNotes();
                p.Version = map.ContainsKey("version") && map["version"] != null ? Convert.ToString(map["version"]).Trim() : "";
                p.Body = map.ContainsKey("body") && map["body"] != null ? Convert.ToString(map["body"]).Trim() : "";
                if (p.Version.Length == 0 || p.Body.Length == 0) return null;
                return p;
            }
            catch
            {
                return null;
            }
        }

        public static void ClearPending()
        {
            try
            {
                string path = PendingPath;
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
            }
        }
    }

    public static class ReleaseNotesText
    {
        public static string Format(string markdown)
        {
            if (string.IsNullOrEmpty(markdown)) return "";
            string s = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");
            string[] lines = s.Split('\n');
            StringBuilder sb = new StringBuilder();
            foreach (string raw in lines)
            {
                string line = raw.TrimEnd();
                string trimmed = line.TrimStart();
                string indent = line.Substring(0, line.Length - trimmed.Length);

                int h = 0;
                while (h < trimmed.Length && trimmed[h] == '#') h++;
                if (h > 0 && (h == trimmed.Length || trimmed[h] == ' '))
                {
                    trimmed = trimmed.Substring(h).TrimStart();
                }
                if (trimmed.Length >= 2 && (trimmed[0] == '-' || trimmed[0] == '*' || trimmed[0] == '•') && trimmed[1] == ' ')
                {
                    trimmed = "• " + trimmed.Substring(2);
                }
                else if (trimmed == "-" || trimmed == "*" || trimmed == "•")
                {
                    trimmed = "•";
                }
                sb.Append(indent).Append(StripInline(trimmed)).Append('\n');
            }
            string result = sb.ToString().TrimEnd('\n');
            result = Regex.Replace(result, @"\n{3,}", "\n\n");
            return result;
        }

        private static string StripInline(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string t = text.Replace("**", "").Replace("__", "").Replace("`", "");
            t = Regex.Replace(t, @"\[([^\]]+)\]\(([^)]+)\)", "$1 ($2)");
            return t;
        }

        public static string Wrap(string text, int maxCols)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (maxCols < 20) maxCols = 20;
            string[] lines = text.Split('\n');
            StringBuilder sb = new StringBuilder();
            foreach (string raw in lines)
            {
                string line = raw.TrimEnd();
                if (line.Length == 0)
                {
                    sb.Append('\n');
                    continue;
                }
                if (line.Length <= maxCols)
                {
                    sb.Append(line).Append('\n');
                    continue;
                }
                int lead = 0;
                while (lead < line.Length && line[lead] == ' ') lead++;
                string body = line.Substring(lead);
                string firstPrefix = new string(' ', lead);
                string contPrefix = firstPrefix;
                if (body.Length >= 2 && body[0] == '•' && body[1] == ' ')
                {
                    firstPrefix = new string(' ', lead) + "• ";
                    contPrefix = new string(' ', lead + 2);
                    body = body.Substring(2);
                }
                string[] words = body.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string pref = firstPrefix;
                string cur = "";
                foreach (string wordRaw in words)
                {
                    string word = wordRaw;
                    while (true)
                    {
                        int cap = Math.Max(8, maxCols - pref.Length);
                        if (cur.Length == 0)
                        {
                            if (word.Length <= cap)
                            {
                                cur = word;
                                break;
                            }
                            sb.Append(pref).Append(word.Substring(0, cap)).Append('\n');
                            word = word.Substring(cap);
                            pref = contPrefix;
                            continue;
                        }
                        if (cur.Length + 1 + word.Length <= cap)
                        {
                            cur += " " + word;
                            break;
                        }
                        sb.Append(pref).Append(cur).Append('\n');
                        pref = contPrefix;
                        cur = "";
                    }
                }
                if (cur.Length > 0) sb.Append(pref).Append(cur).Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }
    }
}
