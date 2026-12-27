using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public class ServerConfig
    {
        public const string CloseAsk = "";
        public const string CloseTray = "tray";
        public const string CloseExit = "exit";

        public int Port = 8765;
        public int DiscoveryPort = 47777;
        public int WebPort = 8080;
        public string Token = "";
        public string CloseAction = CloseAsk;
        public string LastVersion = "";
        public string Theme = Themes.DefaultId;
        public bool ExistedBefore;

        public readonly List<ProgramItem> Programs = new List<ProgramItem>();
        private readonly object programsLock = new object();

        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCDeck");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(DataDir, "config.json"); }
        }

        public static ServerConfig LoadOrCreate()
        {
            ServerConfig cfg = new ServerConfig();
            try
            {
                bool exists = File.Exists(ConfigPath);
                cfg.ExistedBefore = exists;
                if (exists)
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> map = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(ConfigPath));
                    if (map != null)
                    {
                        if (map.ContainsKey("lastVersion") && map["lastVersion"] != null) cfg.LastVersion = Convert.ToString(map["lastVersion"]).Trim();
                        if (map.ContainsKey("theme") && map["theme"] != null) cfg.Theme = Themes.Normalize(Convert.ToString(map["theme"])).Id;
                        if (map.ContainsKey("port")) cfg.Port = Convert.ToInt32(map["port"]);
                        if (map.ContainsKey("discoveryPort")) cfg.DiscoveryPort = Convert.ToInt32(map["discoveryPort"]);
                        if (map.ContainsKey("webPort")) cfg.WebPort = Convert.ToInt32(map["webPort"]);
                        if (map.ContainsKey("token")) cfg.Token = Convert.ToString(map["token"]);
                        if (map.ContainsKey("closeAction"))
                        {
                            string ca = Convert.ToString(map["closeAction"]).Trim().ToLowerInvariant();
                            if (ca == CloseTray || ca == CloseExit) cfg.CloseAction = ca;
                        }
                        if (map.ContainsKey("programs")) LoadPrograms(cfg, map["programs"]);
                    }
                }
            }
            catch
            {
            }
            if (cfg.Port < 1024 || cfg.Port > 65535) cfg.Port = 8765;
            if (cfg.DiscoveryPort < 1024 || cfg.DiscoveryPort > 65535) cfg.DiscoveryPort = 47777;
            if (cfg.WebPort < 1024 || cfg.WebPort > 65535) cfg.WebPort = 8080;
            if (string.IsNullOrEmpty(cfg.Token) || cfg.Token.Length < 4) cfg.Token = GenerateToken();
            cfg.Theme = Themes.Normalize(cfg.Theme).Id;
            cfg.Save();
            return cfg;
        }

        public void Save()
        {
            try
            {
                Dictionary<string, object> map = new Dictionary<string, object>();
                map["port"] = Port;
                map["discoveryPort"] = DiscoveryPort;
                map["webPort"] = WebPort;
                map["token"] = Token;
                map["closeAction"] = CloseAction;
                map["lastVersion"] = LastVersion ?? "";
                map["theme"] = Themes.Normalize(Theme).Id;
                List<Dictionary<string, object>> prog = new List<Dictionary<string, object>>();
                lock (programsLock)
                {
                    foreach (ProgramItem item in Programs)
                    {
                        Dictionary<string, object> pd = new Dictionary<string, object>();
                        pd["id"] = item.Id;
                        pd["name"] = item.Name;
                        pd["path"] = item.Path;
                        pd["icon"] = item.Icon;
                        pd["color"] = item.Color;
                        prog.Add(pd);
                    }
                }
                map["programs"] = prog;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                File.WriteAllText(ConfigPath, ser.Serialize(map), System.Text.Encoding.UTF8);
            }
            catch
            {
            }
        }

        public void SetCloseAction(string action)
        {
            CloseAction = (action == CloseTray || action == CloseExit) ? action : CloseAsk;
            Save();
        }

        public List<ProgramItem> SnapshotPrograms()
        {
            lock (programsLock)
            {
                return new List<ProgramItem>(Programs);
            }
        }

        public bool HasProgramPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            lock (programsLock)
            {
                foreach (ProgramItem item in Programs)
                {
                    if (string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            return false;
        }

        public bool AddProgram(ProgramItem item)
        {
            if (item == null) return false;
            lock (programsLock)
            {
                foreach (ProgramItem ex in Programs)
                {
                    if (string.Equals(ex.Path, item.Path, StringComparison.OrdinalIgnoreCase)) return false;
                }
                Programs.Add(item);
            }
            Save();
            return true;
        }

        public bool RemoveProgram(string id)
        {
            bool removed = false;
            lock (programsLock)
            {
                for (int i = Programs.Count - 1; i >= 0; i--)
                {
                    if (Programs[i].Id == id)
                    {
                        Programs.RemoveAt(i);
                        removed = true;
                    }
                }
            }
            if (removed) Save();
            return removed;
        }

        private static void LoadPrograms(ServerConfig cfg, object rawPrograms)
        {
            if (rawPrograms == null || rawPrograms is string) return;
            System.Collections.IEnumerable seq = rawPrograms as System.Collections.IEnumerable;
            if (seq == null) return;
            foreach (object raw in seq)
            {
                Dictionary<string, object> pd = raw as Dictionary<string, object>;
                if (pd == null) continue;
                string path = pd.ContainsKey("path") && pd["path"] != null ? Convert.ToString(pd["path"]) : "";
                if (path.Length == 0) continue;
                ProgramItem item = new ProgramItem();
                item.Path = path;
                item.Id = pd.ContainsKey("id") && pd["id"] != null ? Convert.ToString(pd["id"]) : "";
                if (item.Id.Length == 0) item.Id = ProgramsHelper.NewId();
                item.Name = pd.ContainsKey("name") && pd["name"] != null ? Convert.ToString(pd["name"]) : "";
                if (item.Name.Length == 0) item.Name = ProgramsHelper.DisplayName(path);
                item.Icon = pd.ContainsKey("icon") && pd["icon"] != null ? Convert.ToString(pd["icon"]) : "";
                if (item.Icon.Length == 0) item.Icon = ProgramsHelper.GuessIcon(path, item.Name);
                item.Color = pd.ContainsKey("color") ? ToArgb(pd["color"]) : ProgramsHelper.GuessColor(path);
                cfg.Programs.Add(item);
            }
        }

        private static int ToArgb(object v)
        {
            try
            {
                if (v is int) return (int)v;
                if (v is long) return unchecked((int)(long)v);
                if (v is uint) return unchecked((int)(uint)v);
                return unchecked((int)Convert.ToInt64(v));
            }
            catch
            {
                return unchecked((int)0xFF3B82F6);
            }
        }

        private static string GenerateToken()
        {
            byte[] bytes = new byte[4];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            uint value = BitConverter.ToUInt32(bytes, 0) % 1000000;
            return value.ToString("D6");
        }
    }
}
