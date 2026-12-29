using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public class PendingApkNotice
    {
        public string Version = "";
        public string Digest = "";
    }

    public class ApkChange
    {
        public string Digest = "";
        public string Version = "";
        public bool FromUpdate;
    }

    public static class ApkUpdateTracker
    {
        public const string PendingFileName = "apknotice.json";

        public static string PendingPath
        {
            get { return Path.Combine(ServerConfig.DataDir, PendingFileName); }
        }

        public static string LocalApkPath()
        {
            string exe = SelfUpdater.ExecutablePath();
            if (string.IsNullOrEmpty(exe)) return "";
            string dir = Path.GetDirectoryName(exe);
            if (string.IsNullOrEmpty(dir)) return "";
            return Path.Combine(dir, SelfUpdater.ApkFileName);
        }

        public static string NormalizeDigest(string value)
        {
            string s = (value ?? "").Trim().ToLowerInvariant();
            if (s.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) s = s.Substring(7);
            if (s.Length != 64) return "";
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return "";
            }
            return s;
        }

        public static string Sha256File(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder(hash.Length * 2);
                    for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                    return sb.ToString();
                }
            }
            catch
            {
                return "";
            }
        }

        public static void SavePending(string version, string digest)
        {
            try
            {
                string d = NormalizeDigest(digest);
                if (d.Length == 0) return;
                Dictionary<string, object> map = new Dictionary<string, object>();
                map["version"] = (version ?? "").Trim();
                map["digest"] = d;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                File.WriteAllText(PendingPath, ser.Serialize(map), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static PendingApkNotice ReadPending()
        {
            try
            {
                string path = PendingPath;
                if (!File.Exists(path)) return null;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> map = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
                if (map == null) return null;
                PendingApkNotice p = new PendingApkNotice();
                p.Version = map.ContainsKey("version") && map["version"] != null ? Convert.ToString(map["version"]).Trim() : "";
                p.Digest = map.ContainsKey("digest") && map["digest"] != null ? NormalizeDigest(Convert.ToString(map["digest"])) : "";
                if (p.Digest.Length == 0) return null;
                return p;
            }
            catch
            {
                return null;
            }
        }

        public static PendingApkNotice TakePending()
        {
            PendingApkNotice pending = ReadPending();
            ClearPending();
            return pending;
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

        public static ApkChange ProcessStartup(ServerConfig cfg, out bool configChanged)
        {
            configChanged = false;
            string oldDigest = cfg.ApkDigest ?? "";
            string oldSeen = cfg.ApkSeenDigest ?? "";
            ApkChange change = null;
            string localHash = Sha256File(LocalApkPath());

            PendingApkNotice pending = TakePending();
            if (pending != null && localHash.Length > 0 &&
                string.Equals(localHash, pending.Digest, StringComparison.OrdinalIgnoreCase))
            {
                string previous = NormalizeDigest(cfg.ApkDigest);
                cfg.ApkDigest = localHash;
                cfg.ApkSeenDigest = localHash;
                if (!string.Equals(previous, localHash, StringComparison.OrdinalIgnoreCase))
                {
                    change = new ApkChange();
                    change.Digest = localHash;
                    change.Version = pending.Version ?? "";
                    change.FromUpdate = true;
                }
            }

            if (localHash.Length > 0)
            {
                string known = NormalizeDigest(cfg.ApkDigest);
                if (known.Length == 0)
                {
                    cfg.ApkDigest = localHash;
                }
                else if (change == null && !string.Equals(known, localHash, StringComparison.OrdinalIgnoreCase))
                {
                    cfg.ApkDigest = localHash;
                    change = new ApkChange();
                    change.Digest = localHash;
                    change.Version = "";
                    change.FromUpdate = false;
                }
            }

            configChanged = !string.Equals(oldDigest, cfg.ApkDigest ?? "", StringComparison.Ordinal) ||
                            !string.Equals(oldSeen, cfg.ApkSeenDigest ?? "", StringComparison.Ordinal);
            return change;
        }

        public static ApkChange CheckLocal(ServerConfig cfg, out bool configChanged)
        {
            configChanged = false;
            string oldDigest = cfg.ApkDigest ?? "";
            ApkChange change = null;
            string localHash = Sha256File(LocalApkPath());
            if (localHash.Length == 0) return null;

            string known = NormalizeDigest(cfg.ApkDigest);
            if (known.Length == 0)
            {
                cfg.ApkDigest = localHash;
            }
            else if (!string.Equals(known, localHash, StringComparison.OrdinalIgnoreCase))
            {
                cfg.ApkDigest = localHash;
                change = new ApkChange();
                change.Digest = localHash;
                change.Version = "";
                change.FromUpdate = false;
            }
            configChanged = !string.Equals(oldDigest, cfg.ApkDigest ?? "", StringComparison.Ordinal);
            return change;
        }

        public static bool ShouldAnnounceReleaseApk(string releaseVersion, string currentVersion, string remoteDigest, string knownLocalDigest, string seenDigest)
        {
            string remote = NormalizeDigest(remoteDigest);
            if (remote.Length == 0) return false;
            if (UpdateChecker.CompareVersions(releaseVersion, currentVersion) != 0) return false;
            string local = NormalizeDigest(knownLocalDigest);
            string seen = NormalizeDigest(seenDigest);
            if (local.Length > 0 && string.Equals(remote, local, StringComparison.OrdinalIgnoreCase)) return false;
            if (string.Equals(remote, seen, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }
    }
}
