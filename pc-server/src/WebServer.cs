using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public class WebServer : IDisposable
    {
        public event Action<string> LogMessage;
        public event Action<int> AuthCountChanged;
        public event Action ProgramsEdited;
        public ThemeSetHandler ThemeSetter;
        public Action ProgramsBroadcaster;

        private readonly ServerConfig config;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private readonly object jsonLock = new object();
        private readonly Dictionary<string, StaticFile> staticFiles = new Dictionary<string, StaticFile>(StringComparer.Ordinal);
        private readonly Dictionary<string, WebSession> sessions = new Dictionary<string, WebSession>();
        private readonly object sessionsLock = new object();
        private readonly Dictionary<string, FailInfo> fails = new Dictionary<string, FailInfo>();
        private readonly object failsLock = new object();
        private TcpListener listener;
        private volatile bool running;
        private int actualPort;

        private class StaticFile
        {
            public string ContentType;
            public byte[] Bytes;
            public string ExtraHeaders;
        }

        private class WebSession
        {
            public string Device;
            public string Remote;
            public DateTime LastSeen;
        }

        private class FailInfo
        {
            public int Count;
            public DateTime Since;
        }

        public WebServer(ServerConfig cfg)
        {
            config = cfg;
            BuildStatic();
        }

        public int ActualPort
        {
            get { return actualPort; }
        }

        public bool Active
        {
            get { return running && actualPort > 0; }
        }

        public int AuthCount
        {
            get
            {
                lock (sessionsLock)
                {
                    return sessions.Count;
                }
            }
        }

        public void Start()
        {
            if (running) return;
            if (config.WebPort <= 0) return;

            int startPort = config.WebPort;
            TcpListener bound = null;
            int port = 0;
            for (int i = 0; i < 10; i++)
            {
                int candidate = startPort + i;
                if (candidate > 65535) break;
                TcpListener l = null;
                try
                {
                    l = new TcpListener(IPAddress.Any, candidate);
                    NetInfo.MakeNonInheritable(l.Server);
                    l.Start(64);
                    bound = l;
                    port = candidate;
                    break;
                }
                catch (SocketException)
                {
                    try { if (l != null) l.Stop(); } catch { }
                }
            }
            if (bound == null)
            {
                Log("Веб-пульт не запущен: порты " + startPort + "–" + Math.Min(startPort + 9, 65535) + " заняты");
                return;
            }

            listener = bound;
            actualPort = port;
            running = true;

            Thread accept = new Thread(AcceptLoop);
            accept.IsBackground = true;
            accept.Name = "PcDeck.Web";
            accept.Start();
            Thread prune = new Thread(PruneLoop);
            prune.IsBackground = true;
            prune.Name = "PcDeck.WebSessions";
            prune.Start();

            Log("Веб-пульт запущен: http://" + WebHostHint() + ":" + port + "/");
        }

        public void Stop()
        {
            if (!running)
            {
                try { if (listener != null) listener.Stop(); } catch { }
                listener = null;
                return;
            }
            running = false;
            try { if (listener != null) listener.Stop(); } catch { }
            listener = null;
            actualPort = 0;
            bool had;
            lock (sessionsLock)
            {
                had = sessions.Count > 0;
                sessions.Clear();
            }
            if (had) RaiseAuthCount();
        }

        public void Dispose()
        {
            Stop();
        }

        private string WebHostHint()
        {
            try
            {
                List<string> ips = NetInfo.GetLocalIPv4();
                if (ips.Count > 0) return ips[0];
            }
            catch
            {
            }
            return "localhost";
        }

        private void Log(string text)
        {
            Action<string> handler = LogMessage;
            if (handler != null) handler(text);
        }

        private void RaiseAuthCount()
        {
            Action<int> handler = AuthCountChanged;
            if (handler != null) handler(AuthCount);
        }

        private void RaiseProgramsEdited()
        {
            Action handler = ProgramsEdited;
            if (handler != null) handler();
        }

        private void TouchSession(string clientId, string device, string remote)
        {
            if (string.IsNullOrEmpty(clientId)) clientId = remote + "|" + device;
            bool added = false;
            lock (sessionsLock)
            {
                WebSession s;
                if (!sessions.TryGetValue(clientId, out s))
                {
                    s = new WebSession();
                    sessions[clientId] = s;
                    added = true;
                }
                s.Device = device;
                s.Remote = remote;
                s.LastSeen = DateTime.UtcNow;
            }
            if (added)
            {
                Log("Подключено устройство: " + device + " (веб, " + remote + ")");
                RaiseAuthCount();
            }
        }

        private void PruneLoop()
        {
            while (running)
            {
                Thread.Sleep(4000);
                if (!running) break;
                List<WebSession> gone = new List<WebSession>();
                lock (sessionsLock)
                {
                    List<string> keys = new List<string>(sessions.Keys);
                    foreach (string k in keys)
                    {
                        if ((DateTime.UtcNow - sessions[k].LastSeen).TotalSeconds > 15)
                        {
                            gone.Add(sessions[k]);
                            sessions.Remove(k);
                        }
                    }
                }
                if (gone.Count > 0)
                {
                    foreach (WebSession s in gone)
                    {
                        Log("Устройство отключилось: " + s.Device + " (веб, " + s.Remote + ")");
                    }
                    RaiseAuthCount();
                }
            }
        }

        private void AcceptLoop()
        {
            while (running)
            {
                TcpClient client;
                try
                {
                    client = listener.AcceptTcpClient();
                    NetInfo.MakeNonInheritable(client.Client);
                }
                catch (SocketException)
                {
                    if (!running) break;
                    Thread.Sleep(50);
                    continue;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (InvalidOperationException)
                {
                    break;
                }
                ThreadPool.QueueUserWorkItem(delegate(object state) { HandleConnection((TcpClient)state); }, client);
            }
        }

        private static int FindHeaderEnd(byte[] data, int length)
        {
            for (int i = 0; i + 3 < length; i++)
            {
                if (data[i] == 13 && data[i + 1] == 10 && data[i + 2] == 13 && data[i + 3] == 10) return i;
            }
            return -1;
        }

        private void HandleConnection(TcpClient client)
        {
            string remote = "?";
            try
            {
                IPEndPoint ep = client.Client.RemoteEndPoint as IPEndPoint;
                if (ep != null) remote = ep.Address.ToString();
            }
            catch
            {
            }
            try
            {
                client.NoDelay = true;
                using (client)
                {
                    NetworkStream stream = client.GetStream();
                    stream.ReadTimeout = 6000;
                    stream.WriteTimeout = 6000;

                    MemoryStream raw = new MemoryStream();
                    byte[] buf = new byte[4096];
                    int headerEnd = -1;
                    while (headerEnd < 0 && raw.Length < 32768)
                    {
                        int n = stream.Read(buf, 0, buf.Length);
                        if (n <= 0) return;
                        raw.Write(buf, 0, n);
                        headerEnd = FindHeaderEnd(raw.GetBuffer(), (int)raw.Length);
                    }
                    if (headerEnd < 0)
                    {
                        SendText(stream, "400 Bad Request", "Bad Request", false);
                        return;
                    }

                    byte[] all = raw.ToArray();
                    string header = Encoding.ASCII.GetString(all, 0, headerEnd);
                    string[] lines = header.Split(new string[] { "\r\n" }, StringSplitOptions.None);
                    string[] reqLine = lines[0].Split(' ');
                    if (reqLine.Length < 2)
                    {
                        SendText(stream, "400 Bad Request", "Bad Request", false);
                        return;
                    }
                    string method = reqLine[0].ToUpperInvariant();
                    string path = reqLine[1];
                    int qi = path.IndexOf('?');
                    if (qi >= 0) path = path.Substring(0, qi);

                    int contentLength = 0;
                    for (int i = 1; i < lines.Length; i++)
                    {
                        int c = lines[i].IndexOf(':');
                        if (c <= 0) continue;
                        string name = lines[i].Substring(0, c).Trim().ToLowerInvariant();
                        if (name == "content-length")
                        {
                            int.TryParse(lines[i].Substring(c + 1).Trim(), out contentLength);
                        }
                    }
                    if (contentLength < 0) contentLength = 0;
                    if (contentLength > 65536)
                    {
                        SendText(stream, "413 Payload Too Large", "Payload Too Large", false);
                        return;
                    }

                    byte[] body = new byte[contentLength];
                    if (contentLength > 0)
                    {
                        int bodyStart = headerEnd + 4;
                        int have = all.Length - bodyStart;
                        if (have > contentLength) have = contentLength;
                        if (have > 0) Buffer.BlockCopy(all, bodyStart, body, 0, have);
                        while (have < contentLength)
                        {
                            int n = stream.Read(body, have, contentLength - have);
                            if (n <= 0) break;
                            have += n;
                        }
                    }

                    HandleRequest(stream, client, method, path, body, remote);
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (SocketException)
            {
            }
            catch (Exception ex)
            {
                Log("Веб-пульт: ошибка запроса (" + remote + "): " + ex.Message);
            }
        }

        private void HandleRequest(NetworkStream stream, TcpClient client, string method, string path, byte[] body, string remote)
        {
            if (path.StartsWith("/api/"))
            {
                if (method != "POST")
                {
                    SendJson(stream, client, "405 Method Not Allowed", ErrorObj("Только POST"));
                    return;
                }
                Dictionary<string, object> req = null;
                try
                {
                    if (body.Length > 0)
                    {
                        string text = Encoding.UTF8.GetString(body);
                        lock (jsonLock) { req = json.Deserialize<Dictionary<string, object>>(text); }
                    }
                }
                catch
                {
                }
                if (req == null)
                {
                    SendJson(stream, client, "200 OK", ErrorObj("Некорректный запрос"));
                    return;
                }

                if (IsBlocked(remote))
                {
                    SendJson(stream, client, "200 OK", ErrorObj("Слишком много попыток. Подождите минуту."));
                    return;
                }

                string token = GetStr(req, "token").Trim();
                if (!TokenEquals(token, config.Token))
                {
                    RecordFail(remote);
                    if (path == "/api/auth") Log("Отклонено подключение (" + remote + "): неверный код");
                    SendJson(stream, client, "200 OK", ErrorObj("Неверный код подключения"));
                    return;
                }
                ClearFails(remote);

                string clientId = GetStr(req, "clientId").Trim();
                string device = SanitizeDevice(GetStr(req, "device"));

                if (path == "/api/auth" || path == "/api/ping")
                {
                    TouchSession(clientId, device, remote);
                    Dictionary<string, object> ok = new Dictionary<string, object>();
                    ok["ok"] = true;
                    ok["pc"] = Environment.MachineName;
                    ok["version"] = UpdateChecker.CurrentVersion;
                    ok["programs"] = ProgramsHelper.ClientButtons(config.SnapshotPrograms(), config.SnapshotPowerButtonStyles());
                    ok["theme"] = Themes.CurrentId;
                    SendJson(stream, client, "200 OK", ok);
                    return;
                }

                if (path == "/api/theme")
                {
                    TouchSession(clientId, device, remote);
                    string wanted = GetStr(req, "theme").Trim().ToLowerInvariant();
                    ThemePalette palette = Themes.Find(wanted);
                    if (palette == null)
                    {
                        SendJson(stream, client, "200 OK", ErrorObj("Неизвестная тема"));
                        return;
                    }
                    ThemeSetHandler setter = ThemeSetter;
                    if (setter == null || !setter(palette.Id, device + " (веб)"))
                    {
                        SendJson(stream, client, "200 OK", ErrorObj("Не удалось сменить тему"));
                        return;
                    }
                    Dictionary<string, object> okTheme = new Dictionary<string, object>();
                    okTheme["ok"] = true;
                    okTheme["theme"] = Themes.CurrentId;
                    SendJson(stream, client, "200 OK", okTheme);
                    return;
                }

                if (path == "/api/button")
                {
                    TouchSession(clientId, device, remote);
                    string buttonId = GetStr(req, "id").Trim();
                    string label;
                    string icon;
                    int color;
                    object rawColor = req.ContainsKey("color") ? req["color"] : null;
                    string error = ProgramsHelper.NormalizeButtonStyle(GetStr(req, "label"), GetStr(req, "icon"), rawColor, out label, out icon, out color);
                    if (error == null && !config.UpdateButtonStyle(buttonId, label, icon, color)) error = "Кнопка не найдена";
                    if (error != null)
                    {
                        SendJson(stream, client, "200 OK", ErrorObj(error));
                        return;
                    }
                    Action broadcaster = ProgramsBroadcaster;
                    if (broadcaster != null)
                    {
                        try { broadcaster(); } catch { }
                    }
                    RaiseProgramsEdited();
                    Log("Кнопка изменена: " + label + " — " + device + " (веб)");
                    Dictionary<string, object> okBtn = new Dictionary<string, object>();
                    okBtn["ok"] = true;
                    okBtn["programs"] = ProgramsHelper.ClientButtons(config.SnapshotPrograms(), config.SnapshotPowerButtonStyles());
                    SendJson(stream, client, "200 OK", okBtn);
                    return;
                }

                if (path == "/api/action")
                {
                    TouchSession(clientId, device, remote);
                    string action = GetStr(req, "action");
                    Dictionary<string, object> prms = null;
                    object rawParams;
                    if (req.TryGetValue("params", out rawParams))
                    {
                        prms = rawParams as Dictionary<string, object>;
                    }
                    Dictionary<string, object> res = new Dictionary<string, object>();
                    try
                    {
                        Dictionary<string, object> extra;
                        string message = WinActions.Execute(action, prms, out extra);
                        res["ok"] = true;
                        if (extra != null)
                        {
                            foreach (KeyValuePair<string, object> kv in extra) res[kv.Key] = kv.Value;
                        }
                        if (!string.IsNullOrEmpty(message)) res["message"] = message;
                        if (!string.Equals((action ?? "").Trim(), "volume", StringComparison.OrdinalIgnoreCase))
                        {
                            Log("• " + action + " — " + device + " (веб)");
                        }
                    }
                    catch (ActionFailedException aex)
                    {
                        res["ok"] = false;
                        res["error"] = aex.Message;
                        Log("• " + action + " — " + device + " (веб): " + aex.Message);
                    }
                    catch (Exception ex)
                    {
                        res["ok"] = false;
                        res["error"] = "Ошибка на ПК: " + ex.Message;
                        Log("• " + action + " — " + device + " (веб): " + ex.Message);
                    }
                    SendJson(stream, client, "200 OK", res);
                    return;
                }

                SendJson(stream, client, "404 Not Found", ErrorObj("Неизвестный метод"));
                return;
            }

            if (method != "GET" && method != "HEAD")
            {
                SendText(stream, "405 Method Not Allowed", "Method Not Allowed", false);
                return;
            }
            string lookup = path == "/" ? "/index.html" : path;
            StaticFile file;
            if (!staticFiles.TryGetValue(lookup, out file))
            {
                SendText(stream, "404 Not Found", "Not Found", false);
                return;
            }
            SendResponse(stream, client, "200 OK", file.ContentType, file.Bytes, file.ExtraHeaders, method == "HEAD");
        }

        private static Dictionary<string, object> ErrorObj(string error)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["ok"] = false;
            d["error"] = error;
            return d;
        }

        private void SendJson(NetworkStream stream, TcpClient client, string status, Dictionary<string, object> obj)
        {
            string text;
            lock (jsonLock)
            {
                text = json.Serialize(obj);
            }
            SendResponse(stream, client, status, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(text), null, false);
        }

        private void SendText(NetworkStream stream, string status, string text, bool headOnly)
        {
            SendResponse(stream, null, status, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(text), null, headOnly);
        }

        private void SendResponse(NetworkStream stream, TcpClient client, string status, string contentType, byte[] body, string extraHeaders, bool headOnly)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("HTTP/1.1 ").Append(status).Append("\r\n");
            sb.Append("Content-Type: ").Append(contentType).Append("\r\n");
            sb.Append("Content-Length: ").Append(body.Length).Append("\r\n");
            sb.Append("Connection: close\r\n");
            sb.Append("Cache-Control: no-store\r\n");
            sb.Append("X-Content-Type-Options: nosniff\r\n");
            sb.Append("Referrer-Policy: no-referrer\r\n");
            sb.Append("X-Frame-Options: DENY\r\n");
            if (!string.IsNullOrEmpty(extraHeaders)) sb.Append(extraHeaders);
            sb.Append("\r\n");
            byte[] head = Encoding.ASCII.GetBytes(sb.ToString());
            stream.Write(head, 0, head.Length);
            if (!headOnly && body.Length > 0) stream.Write(body, 0, body.Length);
            stream.Flush();
            if (client != null)
            {
                try { client.Client.Shutdown(SocketShutdown.Send); } catch { }
            }
        }

        private bool IsBlocked(string ip)
        {
            lock (failsLock)
            {
                FailInfo f;
                if (!fails.TryGetValue(ip, out f)) return false;
                if ((DateTime.UtcNow - f.Since).TotalSeconds > 60)
                {
                    fails.Remove(ip);
                    return false;
                }
                return f.Count >= 20;
            }
        }

        private void RecordFail(string ip)
        {
            lock (failsLock)
            {
                FailInfo f;
                if (!fails.TryGetValue(ip, out f))
                {
                    f = new FailInfo();
                    f.Since = DateTime.UtcNow;
                    fails[ip] = f;
                }
                f.Count++;
            }
        }

        private void ClearFails(string ip)
        {
            lock (failsLock)
            {
                fails.Remove(ip);
            }
        }

        private static string GetStr(Dictionary<string, object> map, string key)
        {
            if (map == null || !map.ContainsKey(key) || map[key] == null) return "";
            return Convert.ToString(map[key]);
        }

        private static string SanitizeDevice(string device)
        {
            if (string.IsNullOrEmpty(device)) return "браузер";
            StringBuilder sb = new StringBuilder();
            foreach (char c in device.Trim())
            {
                if (char.IsControl(c)) continue;
                if (sb.Length >= 40) break;
                sb.Append(c);
            }
            return sb.Length == 0 ? "браузер" : sb.ToString();
        }

        private static bool TokenEquals(string a, string b)
        {
            if (a == null || b == null) return false;
            int diff = a.Length ^ b.Length;
            int len = Math.Min(a.Length, b.Length);
            for (int i = 0; i < len; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static byte[] LoadResource(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        private void AddStatic(string path, string contentType, byte[] bytes, string extraHeaders)
        {
            if (bytes == null) return;
            StaticFile f = new StaticFile();
            f.ContentType = contentType;
            f.Bytes = bytes;
            f.ExtraHeaders = extraHeaders;
            staticFiles[path] = f;
        }

        private void BuildStatic()
        {
            AddStatic("/index.html", "text/html; charset=utf-8", LoadResource("PcDeck.web.index.html"),
                "Content-Security-Policy: default-src 'self'; img-src 'self' data:; style-src 'self'; script-src 'self'; base-uri 'none'; form-action 'none'\r\n");
            AddStatic("/app.css", "text/css; charset=utf-8", LoadResource("PcDeck.web.app.css"), null);
            AddStatic("/app.js", "application/javascript; charset=utf-8", LoadResource("PcDeck.web.app.js"), null);
            AddStatic("/theme.js", "application/javascript; charset=utf-8", LoadResource("PcDeck.web.theme.js"), null);

            string bgHex = "#" + Themes.Current.Bg.R.ToString("X2") + Themes.Current.Bg.G.ToString("X2") + Themes.Current.Bg.B.ToString("X2");
            string manifest = "{\"name\":\"PC Deck\",\"short_name\":\"PC Deck\",\"start_url\":\"/\",\"display\":\"standalone\"," +
                "\"background_color\":\"" + bgHex + "\",\"theme_color\":\"" + bgHex + "\",\"icons\":[" +
                "{\"src\":\"/icon-192.png\",\"sizes\":\"192x192\",\"type\":\"image/png\"}," +
                "{\"src\":\"/icon-512.png\",\"sizes\":\"512x512\",\"type\":\"image/png\"}]}";
            AddStatic("/manifest.webmanifest", "application/manifest+json; charset=utf-8", Encoding.UTF8.GetBytes(manifest), null);

            AddStatic("/favicon.png", "image/png", RenderIcon(64), null);
            AddStatic("/apple-touch-icon.png", "image/png", RenderIcon(180), null);
            AddStatic("/icon-180.png", "image/png", RenderIcon(180), null);
            AddStatic("/icon-192.png", "image/png", RenderIcon(192), null);
            AddStatic("/icon-512.png", "image/png", RenderIcon(512), null);
        }

        private static byte[] RenderIcon(int size)
        {
            using (Bitmap bmp = new Bitmap(size, size))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    RectangleF rect = new RectangleF(size * 0.01f, size * 0.01f, size * 0.98f, size * 0.98f);
                    using (GraphicsPath path = IconFactory.IconPath(rect, size))
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                        new Rectangle(0, 0, size, size),
                        Theme.AccentLight, Theme.Accent2, 45f))
                    {
                        g.FillPath(brush, path);
                    }
                    using (SolidBrush white = new SolidBrush(Color.White))
                    {
                        float scale = size / 108f;
                        int[] xs = new int[] { 35, 49, 63 };
                        int[] ys = new int[] { 40, 58 };
                        foreach (int y in ys)
                        {
                            foreach (int x in xs)
                            {
                                g.FillRectangle(white, x * scale, y * scale, 10f * scale, 10f * scale);
                            }
                        }
                    }
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }
        }
    }
}
