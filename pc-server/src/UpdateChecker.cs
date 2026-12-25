using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public class UpdateInfo
    {
        public bool Ok;
        public bool Available;
        public string Version = "";
        public string Url = "";
        public string Error = "";
    }

    public static class UpdateChecker
    {
        public const string CurrentVersion = "1.5";
        public const string ReleasesApiUrl = "https://api.github.com/repos/zakabx-jpg/pcdeck/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/zakabx-jpg/pcdeck/releases/latest";

        public static UpdateInfo Check()
        {
            string url = Environment.GetEnvironmentVariable("PCDECK_UPDATE_URL");
            if (string.IsNullOrEmpty(url)) url = ReleasesApiUrl;

            UpdateInfo info = new UpdateInfo();
            try
            {
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                req.UserAgent = "PCDeck-Server/" + CurrentVersion;
                req.Accept = "application/vnd.github+json";
                string body;
                using (WebResponse resp = req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    body = sr.ReadToEnd();
                }
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> map = ser.Deserialize<Dictionary<string, object>>(body);
                if (map == null)
                {
                    info.Error = "пустой ответ сервера";
                    return info;
                }
                string tag = map.ContainsKey("tag_name") && map["tag_name"] != null ? Convert.ToString(map["tag_name"]).Trim() : "";
                int[] remote = ParseVersion(tag);
                int[] current = ParseVersion(CurrentVersion);
                if (remote == null || current == null)
                {
                    info.Error = "не удалось разобрать версию «" + tag + "»";
                    return info;
                }
                info.Ok = true;
                info.Version = NormalizeTag(tag);
                if (CompareParts(remote, current) > 0)
                {
                    info.Available = true;
                    string page = map.ContainsKey("html_url") && map["html_url"] != null ? Convert.ToString(map["html_url"]).Trim() : "";
                    if (!IsWebUrl(page)) page = ReleasesPageUrl;
                    info.Url = page;
                }
            }
            catch (Exception ex)
            {
                info.Ok = false;
                info.Available = false;
                info.Error = ex.Message;
            }
            return info;
        }

        public static string NormalizeTag(string tag)
        {
            string s = (tag ?? "").Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            return s;
        }

        public static int[] ParseVersion(string version)
        {
            string s = NormalizeTag(version);
            int cut = s.IndexOfAny(new char[] { '-', '+', ' ' });
            if (cut >= 0) s = s.Substring(0, cut);
            if (s.Length == 0) return null;
            string[] parts = s.Split('.');
            int[] nums = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int v;
                if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out v)) return null;
                nums[i] = v;
            }
            return nums;
        }

        public static int CompareVersions(string a, string b)
        {
            int[] x = ParseVersion(a);
            int[] y = ParseVersion(b);
            if (x == null || y == null) return 0;
            return CompareParts(x, y);
        }

        private static int CompareParts(int[] x, int[] y)
        {
            int n = Math.Max(x.Length, y.Length);
            for (int i = 0; i < n; i++)
            {
                int xa = i < x.Length ? x[i] : 0;
                int yb = i < y.Length ? y[i] : 0;
                if (xa != yb) return xa < yb ? -1 : 1;
            }
            return 0;
        }

        private static bool IsWebUrl(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            return u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps;
        }
    }
}
