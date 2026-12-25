using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public class ServerConfig
    {
        public int Port = 8765;
        public int DiscoveryPort = 47777;
        public int WebPort = 8080;
        public string Token = "";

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
                if (File.Exists(ConfigPath))
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> map = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(ConfigPath));
                    if (map != null)
                    {
                        if (map.ContainsKey("port")) cfg.Port = Convert.ToInt32(map["port"]);
                        if (map.ContainsKey("discoveryPort")) cfg.DiscoveryPort = Convert.ToInt32(map["discoveryPort"]);
                        if (map.ContainsKey("webPort")) cfg.WebPort = Convert.ToInt32(map["webPort"]);
                        if (map.ContainsKey("token")) cfg.Token = Convert.ToString(map["token"]);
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
                JavaScriptSerializer ser = new JavaScriptSerializer();
                File.WriteAllText(ConfigPath, ser.Serialize(map), System.Text.Encoding.UTF8);
            }
            catch
            {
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
