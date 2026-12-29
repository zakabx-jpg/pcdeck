using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace PcDeck
{
    public delegate bool ThemeSetHandler(string id, string source);

    public class DeckServer : IDisposable
    {
        public event Action<string> LogMessage;
        public event Action<int> AuthCountChanged;
        public event Action ProgramsEdited;
        public ThemeSetHandler ThemeSetter;

        private readonly ServerConfig config;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private readonly object jsonLock = new object();
        private readonly List<ClientSession> sessions = new List<ClientSession>();
        private readonly object sessionsLock = new object();
        private TcpListener tcp;
        private UdpClient udp;
        private volatile bool running;

        private class ClientSession
        {
            public TcpClient Client;
            public NetworkStream Stream;
            public StreamReader Reader;
            public StreamWriter Writer;
            public readonly object WriteLock = new object();
            public bool Authenticated;
            public string Device = "устройство";
        }

        public DeckServer(ServerConfig cfg)
        {
            config = cfg;
        }

        public int AuthCount
        {
            get
            {
                lock (sessionsLock)
                {
                    int n = 0;
                    foreach (ClientSession s in sessions)
                    {
                        if (s.Authenticated) n++;
                    }
                    return n;
                }
            }
        }

        public void Start()
        {
            if (running) return;
            running = true;
            try
            {
                tcp = new TcpListener(IPAddress.Any, config.Port);
                NetInfo.MakeNonInheritable(tcp.Server);
                tcp.Start(16);
            }
            catch
            {
                running = false;
                throw;
            }
            Thread accept = new Thread(AcceptLoop);
            accept.IsBackground = true;
            accept.Name = "PcDeck.Accept";
            accept.Start();
            Thread discovery = new Thread(DiscoveryLoop);
            discovery.IsBackground = true;
            discovery.Name = "PcDeck.Discovery";
            discovery.Start();
            Log("Сервер запущен: TCP " + config.Port + ", поиск UDP " + config.DiscoveryPort);
        }

        public void Stop()
        {
            if (!running) return;
            running = false;
            try { if (tcp != null) tcp.Stop(); } catch { }
            try { if (udp != null) udp.Close(); } catch { }
            List<ClientSession> copy;
            lock (sessionsLock)
            {
                copy = new List<ClientSession>(sessions);
            }
            foreach (ClientSession s in copy)
            {
                try { s.Client.Close(); } catch { }
            }
        }

        public void Dispose()
        {
            Stop();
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

        private string Serialize(object obj)
        {
            lock (jsonLock)
            {
                return json.Serialize(obj);
            }
        }

        private Dictionary<string, object> ParseObject(string line)
        {
            lock (jsonLock)
            {
                return json.Deserialize<Dictionary<string, object>>(line);
            }
        }

        private static string GetStr(Dictionary<string, object> map, string key)
        {
            if (map == null || !map.ContainsKey(key) || map[key] == null) return "";
            return Convert.ToString(map[key]);
        }

        private static string SanitizeDevice(string device)
        {
            if (string.IsNullOrEmpty(device)) return "устройство";
            StringBuilder sb = new StringBuilder();
            foreach (char c in device.Trim())
            {
                if (char.IsControl(c)) continue;
                if (sb.Length >= 40) break;
                sb.Append(c);
            }
            return sb.Length == 0 ? "устройство" : sb.ToString();
        }

        private static bool TokenEquals(string a, string b)
        {
            if (a == null || b == null) return false;
            int diff = a.Length ^ b.Length;
            int len = Math.Min(a.Length, b.Length);
            for (int i = 0; i < len; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private bool Send(ClientSession s, Dictionary<string, object> obj)
        {
            string line = Serialize(obj);
            try
            {
                lock (s.WriteLock)
                {
                    if (s.Writer == null) return false;
                    s.Writer.WriteLine(line);
                    s.Writer.Flush();
                }
                return true;
            }
            catch
            {
                try { s.Client.Close(); } catch { }
                return false;
            }
        }

        private void SendError(ClientSession s, string error)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["type"] = "error";
            d["error"] = error;
            Send(s, d);
        }

        public void BroadcastPrograms()
        {
            Dictionary<string, object> msg = new Dictionary<string, object>();
            msg["type"] = "programs";
            msg["programs"] = ProgramsHelper.ClientButtons(config.SnapshotPrograms(), config.SnapshotPowerButtonStyles());
            List<ClientSession> copy;
            lock (sessionsLock)
            {
                copy = new List<ClientSession>(sessions);
            }
            foreach (ClientSession s in copy)
            {
                if (s.Authenticated) Send(s, msg);
            }
        }

        public void BroadcastTheme()
        {
            Dictionary<string, object> msg = new Dictionary<string, object>();
            msg["type"] = "theme";
            msg["theme"] = Themes.CurrentId;
            List<ClientSession> copy;
            lock (sessionsLock)
            {
                copy = new List<ClientSession>(sessions);
            }
            foreach (ClientSession s in copy)
            {
                if (s.Authenticated) Send(s, msg);
            }
        }

        private void AcceptLoop()
        {
            while (running)
            {
                TcpClient client;
                try
                {
                    client = tcp.AcceptTcpClient();
                    NetInfo.MakeNonInheritable(client.Client);
                }
                catch
                {
                    if (!running) break;
                    Thread.Sleep(100);
                    continue;
                }
                Thread worker = new Thread(delegate() { HandleClient(client); });
                worker.IsBackground = true;
                worker.Name = "PcDeck.Client";
                worker.Start();
            }
        }

        private void HandleClient(TcpClient client)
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

            ClientSession s = new ClientSession();
            s.Client = client;
            lock (sessionsLock) { sessions.Add(s); }
            bool hadAuth = false;
            try
            {
                client.NoDelay = true;
                s.Stream = client.GetStream();
                s.Stream.ReadTimeout = 8000;
                s.Stream.WriteTimeout = 8000;
                s.Reader = new StreamReader(s.Stream, new UTF8Encoding(false), false, 4096, true);
                s.Writer = new StreamWriter(s.Stream, new UTF8Encoding(false), 4096, true);
                s.Writer.NewLine = "\n";

                string line = s.Reader.ReadLine();
                Dictionary<string, object> msg = null;
                try
                {
                    if (line != null) msg = ParseObject(line);
                }
                catch
                {
                }
                string type = msg != null ? GetStr(msg, "type").Trim().ToLowerInvariant() : "";
                if (type != "auth")
                {
                    Dictionary<string, object> need = new Dictionary<string, object>();
                    need["type"] = "auth";
                    need["ok"] = false;
                    need["error"] = "Требуется авторизация";
                    Send(s, need);
                    return;
                }

                string token = GetStr(msg, "token").Trim();
                if (!TokenEquals(token, config.Token))
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["type"] = "auth";
                    err["ok"] = false;
                    err["error"] = "Неверный код подключения";
                    Send(s, err);
                    Log("Отклонено подключение (" + remote + "): неверный код");
                    return;
                }

                s.Authenticated = true;
                hadAuth = true;
                s.Device = SanitizeDevice(GetStr(msg, "device"));
                Dictionary<string, object> ok = new Dictionary<string, object>();
                ok["type"] = "auth";
                ok["ok"] = true;
                ok["pc"] = Environment.MachineName;
                ok["version"] = UpdateChecker.CurrentVersion;
                ok["programs"] = ProgramsHelper.ClientButtons(config.SnapshotPrograms(), config.SnapshotPowerButtonStyles());
                ok["theme"] = Themes.CurrentId;
                Send(s, ok);
                Log("Подключено устройство: " + s.Device + " (" + remote + ")");
                RaiseAuthCount();

                s.Stream.ReadTimeout = 90000;
                while (running)
                {
                    line = s.Reader.ReadLine();
                    if (line == null) break;
                    line = line.Trim();
                    if (line.Length == 0) continue;

                    Dictionary<string, object> m;
                    try
                    {
                        m = ParseObject(line);
                    }
                    catch
                    {
                        SendError(s, "Некорректный запрос");
                        continue;
                    }
                    if (m == null) continue;
                    HandleMessage(s, m);
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Exception ex)
            {
                Log("Ошибка соединения (" + remote + "): " + ex.Message);
            }
            finally
            {
                lock (sessionsLock) { sessions.Remove(s); }
                try { client.Close(); } catch { }
                if (hadAuth)
                {
                    Log("Устройство отключилось: " + s.Device + " (" + remote + ")");
                    RaiseAuthCount();
                }
            }
        }

        private void HandleMessage(ClientSession s, Dictionary<string, object> m)
        {
            string type = GetStr(m, "type").Trim().ToLowerInvariant();
            if (type == "ping")
            {
                Dictionary<string, object> pong = new Dictionary<string, object>();
                pong["type"] = "pong";
                pong["theme"] = Themes.CurrentId;
                Send(s, pong);
                return;
            }
            if (type == "action")
            {
                long id = 0;
                if (m.ContainsKey("id") && m["id"] != null)
                {
                    try { id = Convert.ToInt64(m["id"]); } catch { }
                }
                string action = GetStr(m, "action");
                Dictionary<string, object> prms = null;
                if (m.ContainsKey("params") && m["params"] is Dictionary<string, object>)
                {
                    prms = (Dictionary<string, object>)m["params"];
                }

                Dictionary<string, object> res = new Dictionary<string, object>();
                res["type"] = "result";
                res["id"] = id;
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
                        Log("• " + action + " — " + s.Device);
                    }
                }
                catch (ActionFailedException aex)
                {
                    res["ok"] = false;
                    res["error"] = aex.Message;
                    Log("• " + action + " — " + s.Device + ": " + aex.Message);
                }
                catch (Exception ex)
                {
                    res["ok"] = false;
                    res["error"] = "Ошибка на ПК: " + ex.Message;
                    Log("• " + action + " — " + s.Device + ": " + ex.Message);
                }
                Send(s, res);
                return;
            }
            if (type == "theme")
            {
                string wanted = GetStr(m, "theme").Trim().ToLowerInvariant();
                ThemePalette palette = Themes.Find(wanted);
                if (palette == null)
                {
                    SendError(s, "Неизвестная тема: " + wanted);
                    return;
                }
                ThemeSetHandler setter = ThemeSetter;
                if (setter == null || !setter(palette.Id, s.Device))
                {
                    SendError(s, "Не удалось сменить тему");
                    return;
                }
                return;
            }
            if (type == "editbutton")
            {
                long id = 0;
                if (m.ContainsKey("id") && m["id"] != null)
                {
                    try { id = Convert.ToInt64(m["id"]); } catch { }
                }
                Dictionary<string, object> res = new Dictionary<string, object>();
                res["type"] = "result";
                res["id"] = id;
                string buttonId = GetStr(m, "buttonId").Trim();
                string label;
                string icon;
                int color;
                object rawColor = m.ContainsKey("color") ? m["color"] : null;
                string error = ProgramsHelper.NormalizeButtonStyle(GetStr(m, "label"), GetStr(m, "icon"), rawColor, out label, out icon, out color);
                if (error == null && !config.UpdateButtonStyle(buttonId, label, icon, color)) error = "Кнопка не найдена";
                if (error != null)
                {
                    res["ok"] = false;
                    res["error"] = error;
                    Send(s, res);
                    return;
                }
                BroadcastPrograms();
                Log("Кнопка изменена: " + label + " — " + s.Device);
                RaiseProgramsEdited();
                res["ok"] = true;
                res["message"] = "Кнопка сохранена";
                Send(s, res);
                return;
            }
            if (type == "hello") return;
            SendError(s, "Неизвестный тип сообщения: " + type);
        }

        private void DiscoveryLoop()
        {
            try
            {
                udp = new UdpClient();
                NetInfo.MakeNonInheritable(udp.Client);
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.ExclusiveAddressUse = false;
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, config.DiscoveryPort));

                while (running)
                {
                    IPEndPoint remote = null;
                    byte[] data;
                    try
                    {
                        data = udp.Receive(ref remote);
                    }
                    catch (SocketException)
                    {
                        if (!running) break;
                        continue;
                    }
                    catch (ObjectDisposedException)
                    {
                        break;
                    }
                    if (remote == null) continue;
                    string text = Encoding.UTF8.GetString(data).Trim();
                    if (text != "PCDECK_DISCOVER_V1") continue;

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["magic"] = "PCDECK_SERVER";
                    resp["name"] = Environment.MachineName;
                    resp["port"] = config.Port;
                    resp["v"] = 1;
                    byte[] outBytes = Encoding.UTF8.GetBytes(Serialize(resp));
                    try
                    {
                        udp.Send(outBytes, outBytes.Length, remote);
                    }
                    catch
                    {
                    }
                }
            }
            catch (Exception ex)
            {
                if (running) Log("Автопоиск в сети недоступен (UDP " + config.DiscoveryPort + "): " + ex.Message);
            }
        }
    }
}
