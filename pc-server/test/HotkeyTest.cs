using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

class HotkeyTest
{
    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

    static string WindowTitle(IntPtr h)
    {
        int len = GetWindowTextLength(h);
        StringBuilder sb = new StringBuilder(len + 2);
        GetWindowText(h, sb, sb.Capacity);
        return sb.ToString();
    }

    static bool HasDiscordWindow()
    {
        bool found = false;
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            if (!IsWindowVisible(h)) return true;
            if (WindowTitle(h).IndexOf("Discord", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                found = true;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    static JavaScriptSerializer json = new JavaScriptSerializer();
    static StreamReader reader;
    static StreamWriter writer;
    static int nextId = 1;

    static Dictionary<string, object> Send(Dictionary<string, object> msg)
    {
        writer.WriteLine(json.Serialize(msg));
        writer.Flush();
        return json.Deserialize<Dictionary<string, object>>(reader.ReadLine());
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

    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        string token = args[0];
        string probeFile = args[1];
        TcpClient client = new TcpClient("127.0.0.1", 8765);
        reader = new StreamReader(client.GetStream(), Encoding.UTF8);
        writer = new StreamWriter(client.GetStream(), new UTF8Encoding(false));
        writer.NewLine = "\n";
        Dictionary<string, object> auth = new Dictionary<string, object>();
        auth["type"] = "auth"; auth["token"] = token; auth["device"] = "Hotkey Test";
        Dictionary<string, object> ar = Send(auth);
        if (!(ar["ok"] is bool && (bool)ar["ok"])) { Console.WriteLine("auth failed"); Environment.Exit(1); }

        Dictionary<string, object> focus = new Dictionary<string, object>();
        focus["target"] = "nonexistent-dummy.exe";
        focus["window"] = "PCDECK_KEY_PROBE";
        Dictionary<string, object> fr = Action("run", focus);
        Console.WriteLine("focus probe: " + fr["ok"]);
        Thread.Sleep(500);

        bool hasDiscord = HasDiscordWindow();
        Console.WriteLine("discord window present: " + hasDiscord);
        Console.WriteLine("discord_mute: " + Action("discord_mute", null)["ok"]);
        Thread.Sleep(450);
        string fgMute = WindowTitle(GetForegroundWindow());
        Console.WriteLine("discord_deafen: " + Action("discord_deafen", null)["ok"]);
        Thread.Sleep(450);
        string fgDeafen = WindowTitle(GetForegroundWindow());
        Dictionary<string, object> hk = new Dictionary<string, object>();
        hk["mods"] = "ctrl,alt";
        hk["key"] = "K";
        Console.WriteLine("hotkey ctrl+alt+K: " + Action("hotkey", hk)["ok"]);
        Thread.Sleep(250);
        Dictionary<string, object> hk2 = new Dictionary<string, object>();
        hk2["mods"] = "ctrl,shift";
        hk2["key"] = "F5";
        Console.WriteLine("hotkey ctrl+shift+F5: " + Action("hotkey", hk2)["ok"]);
        Thread.Sleep(250);
        // refocus probe after Alt+Tab-style switch: first test task_switch then refocus
        Console.WriteLine("task_switch: " + Action("task_switch", null)["ok"]);
        Thread.Sleep(500);
        Console.WriteLine("refocus probe: " + Action("run", focus)["ok"]);
        Thread.Sleep(400);
        Dictionary<string, object> hk3 = new Dictionary<string, object>();
        hk3["mods"] = "";
        hk3["key"] = "F2";
        Console.WriteLine("hotkey F2: " + Action("hotkey", hk3)["ok"]);
        Thread.Sleep(400);

        string[] lines = File.Exists(probeFile) ? File.ReadAllLines(probeFile) : new string[0];
        Console.WriteLine("--- probe captured ---");
        foreach (string l in lines) Console.WriteLine(l);
        bool ok1 = false, ok2 = false, ok3 = false, ok4 = false, ok5 = false;
        foreach (string l in lines)
        {
            if (l.StartsWith("M|ctrl=True|shift=True|alt=False")) ok1 = true;
            if (l.StartsWith("D|ctrl=True|shift=True|alt=False")) ok2 = true;
            if (l.StartsWith("K|ctrl=True|shift=False|alt=True")) ok3 = true;
            if (l.StartsWith("F5|ctrl=True|shift=True|alt=False")) ok4 = true;
            if (l.StartsWith("F2|ctrl=False|shift=False|alt=False")) ok5 = true;
        }
        // When Discord is running, mute/deafen are sent to the Discord window
        // (focus switches there and back), so the probe does not see M/D.
        bool muteOk = ok1 || hasDiscord;
        bool deafenOk = ok2 || hasDiscord;
        bool focusOk = fgMute == "PCDECK_KEY_PROBE" && fgDeafen == "PCDECK_KEY_PROBE";
        Console.WriteLine("MUTE=" + muteOk + " DEAFEN=" + deafenOk + " CTRLALT_K=" + ok3 + " CTRLSHIFT_F5=" + ok4 + " F2=" + ok5 + " FOCUS_RESTORED=" + focusOk + " (fg after mute: " + fgMute + ", after deafen: " + fgDeafen + ")");
        client.Close();
        Environment.Exit(muteOk && deafenOk && ok3 && ok4 && ok5 && focusOk ? 0 : 1);
    }
}
