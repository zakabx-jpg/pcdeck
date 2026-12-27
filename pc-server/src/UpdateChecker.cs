using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public class UpdateAsset
    {
        public string Name = "";
        public string Url = "";
        public long Size;
        public string Sha256 = "";

        public bool Usable
        {
            get { return !string.IsNullOrEmpty(Url) && Sha256.Length == 64; }
        }
    }

    public class UpdateInfo
    {
        public bool Ok;
        public bool Available;
        public string Version = "";
        public string Url = "";
        public string Body = "";
        public string Error = "";
        public UpdateAsset ServerAsset;
        public UpdateAsset ApkAsset;
    }

    public static class UpdateChecker
    {
        public const string CurrentVersion = "1.13";
        public const string ReleasesApiUrl = "https://api.github.com/repos/zakabx-jpg/pcdeck/releases/latest";
        public const string ReleasesBaseUrl = "https://api.github.com/repos/zakabx-jpg/pcdeck/releases";
        public const string ReleasesPageUrl = "https://github.com/zakabx-jpg/pcdeck/releases/latest";

        public static UpdateInfo Check()
        {
            return Fetch(ReleasesApiUrl);
        }

        public static UpdateInfo CheckCurrent()
        {
            return Fetch(ReleasesBaseUrl + "/tags/v" + CurrentVersion);
        }

        private static UpdateInfo Fetch(string defaultUrl)
        {
            string overrideUrl = Environment.GetEnvironmentVariable("PCDECK_UPDATE_URL");
            bool allowHttp = false;
            if (!string.IsNullOrEmpty(overrideUrl))
            {
                Uri ou;
                if (Uri.TryCreate(overrideUrl, UriKind.Absolute, out ou) && ou.Scheme == Uri.UriSchemeHttp) allowHttp = true;
            }
            string url = string.IsNullOrEmpty(overrideUrl) ? defaultUrl : overrideUrl;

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
                info.Body = map.ContainsKey("body") && map["body"] != null ? Convert.ToString(map["body"]).Trim() : "";
                if (CompareParts(remote, current) > 0)
                {
                    info.Available = true;
                    string page = map.ContainsKey("html_url") && map["html_url"] != null ? Convert.ToString(map["html_url"]).Trim() : "";
                    if (!IsWebUrl(page)) page = ReleasesPageUrl;
                    info.Url = page;
                    info.ServerAsset = FindAsset(map, "PCDeck.Server.exe", allowHttp);
                    info.ApkAsset = FindAsset(map, "PCDeck.apk", allowHttp);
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

        private static UpdateAsset FindAsset(Dictionary<string, object> release, string fileName, bool allowHttp)
        {
            object raw;
            if (!release.TryGetValue("assets", out raw)) return null;
            if (raw == null || raw is string) return null;
            System.Collections.IEnumerable arr = raw as System.Collections.IEnumerable;
            if (arr == null) return null;
            foreach (object item in arr)
            {
                Dictionary<string, object> a = item as Dictionary<string, object>;
                if (a == null) continue;
                string name = a.ContainsKey("name") && a["name"] != null ? Convert.ToString(a["name"]).Trim() : "";
                if (!string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase)) continue;
                string state = a.ContainsKey("state") && a["state"] != null ? Convert.ToString(a["state"]).Trim() : "";
                if (state.Length > 0 && !string.Equals(state, "uploaded", StringComparison.OrdinalIgnoreCase)) continue;
                string url = a.ContainsKey("browser_download_url") && a["browser_download_url"] != null ? Convert.ToString(a["browser_download_url"]).Trim() : "";
                if (!IsAllowedAssetUrl(url, allowHttp)) return null;
                UpdateAsset res = new UpdateAsset();
                res.Name = name;
                res.Url = url;
                res.Sha256 = NormalizeSha256(a.ContainsKey("digest") && a["digest"] != null ? Convert.ToString(a["digest"]) : "");
                long size;
                if (a.ContainsKey("size") && a["size"] != null && long.TryParse(Convert.ToString(a["size"]), NumberStyles.None, CultureInfo.InvariantCulture, out size) && size > 0)
                {
                    res.Size = size;
                }
                return res;
            }
            return null;
        }

        private static bool IsAllowedAssetUrl(string url, bool allowHttp)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (u.Scheme == Uri.UriSchemeHttps) return true;
            return allowHttp && u.Scheme == Uri.UriSchemeHttp;
        }

        private static string NormalizeSha256(string digest)
        {
            if (string.IsNullOrEmpty(digest)) return "";
            string s = digest.Trim();
            if (s.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) s = s.Substring(7);
            s = s.Trim().ToLowerInvariant();
            if (s.Length != 64) return "";
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return "";
            }
            return s;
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
