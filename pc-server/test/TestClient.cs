using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

class TestClient
{
    const int Port = 8765;
    static int passed = 0;
    static int failed = 0;
    static JavaScriptSerializer json = new JavaScriptSerializer();
    static StreamReader reader;
    static StreamWriter writer;
    static int nextId = 1;

    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);

    static void Check(string name, bool ok, string extra)
    {
        if (ok) { passed++; Console.WriteLine("PASS  " + name + (extra != null ? "  [" + extra + "]" : "")); }
        else { failed++; Console.WriteLine("FAIL  " + name + (extra != null ? "  [" + extra + "]" : "")); }
    }

    static Dictionary<string, object> Send(Dictionary<string, object> msg)
    {
        writer.WriteLine(json.Serialize(msg));
        writer.Flush();
        string line = reader.ReadLine();
        if (line == null) throw new Exception("connection closed");
        return json.Deserialize<Dictionary<string, object>>(line);
    }

    static Dictionary<string, object> Action(string action, Dictionary<string, object> prms)
    {
        Dictionary<string, object> msg = new Dictionary<string, object>();
        msg["type"] = "action";
        msg["id"] = nextId++;
        msg["action"] = action;
        msg["params"] = prms ?? new Dictionary<string, object>();
        return Send(msg);
    }

    static bool GetBool(Dictionary<string, object> d, string key)
    {
        return d.ContainsKey(key) && d[key] is bool && (bool)d[key];
    }

    static string GetStr(Dictionary<string, object> d, string key)
    {
        return d.ContainsKey(key) && d[key] != null ? Convert.ToString(d[key]) : "";
    }

    static string WindowTitle(IntPtr h)
    {
        StringBuilder sb = new StringBuilder(512);
        GetWindowText(h, sb, sb.Capacity);
        return sb.ToString();
    }

    static IntPtr FindWindowByPid(int pid)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            if (!IsWindowVisible(h)) return true;
            uint wpid;
            GetWindowThreadProcessId(h, out wpid);
            if ((int)wpid != pid) return true;
            if (WindowTitle(h).Length == 0) return true;
            found = h;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    static int ForegroundPid()
    {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        return (int)pid;
    }

    static int FindNotepadPid()
    {
        Process[] procs = Process.GetProcessesByName("notepad");
        foreach (Process p in procs)
        {
            IntPtr h = FindWindowByPid(p.Id);
            if (h != IntPtr.Zero) return p.Id;
        }
        return -1;
    }

    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        string token = args.Length > 0 ? args[0] : "000000";
        int port = args.Length > 1 ? int.Parse(args[1]) : Port;

        // 1. UDP discovery (unicast)
        try
        {
            UdpClient udp = new UdpClient();
            udp.Client.ReceiveTimeout = 1500;
            byte[] q = Encoding.UTF8.GetBytes("PCDECK_DISCOVER_V1");
            udp.Send(q, q.Length, "127.0.0.1", 47777);
            System.Net.IPEndPoint ep = new System.Net.IPEndPoint(System.Net.IPAddress.Any, 0);
            byte[] resp = udp.Receive(ref ep);
            string text = Encoding.UTF8.GetString(resp);
            Dictionary<string, object> d = json.Deserialize<Dictionary<string, object>>(text);
            Check("UDP discovery", GetStr(d, "magic") == "PCDECK_SERVER" && Convert.ToInt32(d["port"]) == port, text);
            udp.Close();
        }
        catch (Exception ex) { Check("UDP discovery", false, ex.Message); }

        // 2. Wrong token
        try
        {
            TcpClient bad = new TcpClient("127.0.0.1", port);
            StreamReader br = new StreamReader(bad.GetStream(), Encoding.UTF8);
            StreamWriter bw = new StreamWriter(bad.GetStream(), new UTF8Encoding(false));
            bw.NewLine = "\n";
            Dictionary<string, object> auth = new Dictionary<string, object>();
            auth["type"] = "auth"; auth["token"] = "999999"; auth["device"] = "BadClient"; auth["v"] = 1;
            bw.WriteLine(json.Serialize(auth)); bw.Flush();
            string line = br.ReadLine();
            Dictionary<string, object> d = line != null ? json.Deserialize<Dictionary<string, object>>(line) : null;
            Check("Wrong token rejected", d != null && !GetBool(d, "ok"), line);
            bad.Close();
        }
        catch (Exception ex) { Check("Wrong token rejected", false, ex.Message); }

        // 3. Good auth
        TcpClient client = new TcpClient("127.0.0.1", port);
        reader = new StreamReader(client.GetStream(), Encoding.UTF8);
        writer = new StreamWriter(client.GetStream(), new UTF8Encoding(false));
        writer.NewLine = "\n";
        writer.AutoFlush = false;
        Dictionary<string, object> authOk = new Dictionary<string, object>();
        authOk["type"] = "auth"; authOk["token"] = token; authOk["device"] = "Protocol Test"; authOk["v"] = 1;
        Dictionary<string, object> authResp = Send(authOk);
        Check("Auth ok", GetBool(authResp, "ok"), GetStr(authResp, "pc"));
        if (!GetBool(authResp, "ok")) { Environment.Exit(1); }

        Check("Ping", GetStr(Send(new Dictionary<string, object> { { "type", "ping" } }), "type") == "pong", null);

        Dictionary<string, object> badAction = Action("does_not_exist", null);
        Check("Unknown action error", !GetBool(badAction, "ok") && GetStr(badAction, "error").Length > 0, GetStr(badAction, "error"));

        // 4. Run notepad and focus it
        Dictionary<string, object> prms = new Dictionary<string, object>();
        prms["target"] = "notepad.exe";
        prms["window"] = "notepad";
        Dictionary<string, object> runRes = Action("run", prms);
        Check("Run notepad", GetBool(runRes, "ok"), GetStr(runRes, "error"));
        Thread.Sleep(700);
        int npid = FindNotepadPid();
        Check("Notepad window exists", npid > 0, "pid=" + npid);
        if (npid > 0)
        {
            IntPtr h = FindWindowByPid(npid);
            bool fg = ForegroundPid() == npid;
            Check("Notepad focused", fg, "fgPid=" + ForegroundPid());
            if (fg)
            {
                Dictionary<string, object> r = Action("window_minimize", null);
                Thread.Sleep(350);
                Check("Minimize notepad", GetBool(r, "ok") && IsIconic(h), "iconic=" + IsIconic(h) + " err=" + GetStr(r, "error"));

                Dictionary<string, object> fpr = new Dictionary<string, object>();
                fpr["target"] = "notepad.exe";
                fpr["window"] = "notepad";
                r = Action("run", fpr);
                Thread.Sleep(500);
                Check("Focus existing notepad", GetBool(r, "ok") && !IsIconic(h) && ForegroundPid() == npid && IsWindow(h), "iconic=" + IsIconic(h) + " fg=" + (ForegroundPid() == npid) + " err=" + GetStr(r, "error"));

                r = Action("window_maximize", null);
                Thread.Sleep(350);
                Check("Maximize notepad", GetBool(r, "ok") && IsZoomed(h), "zoomed=" + IsZoomed(h) + " err=" + GetStr(r, "error"));

                r = Action("window_maximize", null);
                Thread.Sleep(350);
                Check("Restore notepad", GetBool(r, "ok") && !IsZoomed(h), "zoomed=" + IsZoomed(h) + " err=" + GetStr(r, "error"));

                if (ForegroundPid() == npid)
                {
                    r = Action("window_close", null);
                    Thread.Sleep(700);
                    bool stillOpen = false;
                    try { Process p = Process.GetProcessById(npid); stillOpen = !p.HasExited; } catch { stillOpen = false; }
                    Check("Close notepad", GetBool(r, "ok") && !stillOpen, "stillOpen=" + stillOpen + " err=" + GetStr(r, "error"));
                    if (stillOpen) { try { Process.GetProcessById(npid).Kill(); } catch { } }
                }
                else
                {
                    Check("Close notepad", false, "notepad lost foreground, skipped");
                    try { Process.GetProcessById(npid).Kill(); } catch { }
                }
            }
        }
        client.Close();
        Console.WriteLine();
        Console.WriteLine("RESULT: " + passed + " passed, " + failed + " failed");
        Environment.Exit(failed == 0 ? 0 : 1);
    }
}
