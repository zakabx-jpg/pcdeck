using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace PcDeck
{
    public class ActionFailedException : Exception
    {
        public ActionFailedException(string message) : base(message) { }
    }

    public static class WinActions
    {
        private const int SW_SHOW = 5;
        private const int SW_MINIMIZE = 6;
        private const int SW_RESTORE = 9;
        private const int SW_MAXIMIZE = 3;
        private const uint WM_CLOSE = 0x0010;
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TOOLWINDOW = 0x00000080;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint INPUT_KEYBOARD = 1;

        private static readonly Dictionary<string, int> KeyMap = BuildKeyMap();
        private static readonly object ExecuteLock = new object();

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        // x64 INPUT: 4 bytes type + 4 bytes padding + 32 bytes union = 40 bytes.
        [StructLayout(LayoutKind.Explicit, Size = 40)]
        private struct INPUT
        {
            [FieldOffset(0)] public uint type;
            [FieldOffset(8)] public KEYBDINPUT ki;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern void SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool LockWorkStation();

        public static string Execute(string action, Dictionary<string, object> p)
        {
            Dictionary<string, object> extra;
            return Execute(action, p, out extra);
        }

        public static string Execute(string action, Dictionary<string, object> p, out Dictionary<string, object> extra)
        {
            lock (ExecuteLock)
            {
                return ExecuteCore(action, p, out extra);
            }
        }

        private static string ExecuteCore(string action, Dictionary<string, object> p, out Dictionary<string, object> extra)
        {
            extra = null;
            if (string.IsNullOrEmpty(action)) throw new ActionFailedException("Не указано действие");
            switch (action.Trim().ToLowerInvariant())
            {
                case "discord_mute":
                    return DiscordHotkey(new string[] { "ctrl", "shift" }, "M");
                case "discord_deafen":
                    return DiscordHotkey(new string[] { "ctrl", "shift" }, "D");
                case "discord_focus":
                    return DiscordFocus();
                case "window_minimize":
                    return MinimizeForeground();
                case "window_maximize":
                    return ToggleMaximizeForeground();
                case "window_close":
                    return CloseForeground();
                case "show_desktop":
                    return ShowDesktop();
                case "task_switch":
                    RequireInput(PressHotkey(new string[] { "alt" }, "TAB"));
                    return null;
                case "media":
                    return Media(GetString(p, "command"));
                case "volume":
                    return Volume(p, out extra);
                case "lock":
                    if (!LockWorkStation()) throw new ActionFailedException("Не удалось заблокировать компьютер");
                    return null;
                case "power":
                    return Power(GetString(p, "command"));
                case "screenshot":
                    RequireInput(PressHotkey(new string[] { "win", "shift" }, "S"));
                    return null;
                case "explorer":
                    RunProcess("explorer.exe", "");
                    return null;
                case "run":
                    return RunFromParams(p);
                case "hotkey":
                    RequireInput(PressHotkey(ParseMods(GetString(p, "mods")), GetString(p, "key")));
                    return null;
                case "app_hotkey":
                    return AppHotkey(p);
                default:
                    throw new ActionFailedException("Неизвестное действие: " + action);
            }
        }

        private static void RequireInput(bool sent)
        {
            if (!sent)
                throw new ActionFailedException("Windows заблокировала нажатия: активное окно запущено от имени администратора. Перезапустите сервер от имени администратора (меню в трее) или сверните это окно.");
        }

        private static string GetString(Dictionary<string, object> p, string key)
        {
            if (p == null || !p.ContainsKey(key) || p[key] == null) return "";
            return Convert.ToString(p[key]);
        }

        private static int GetInt(Dictionary<string, object> p, string key, int fallback)
        {
            if (p == null || !p.ContainsKey(key) || p[key] == null) return fallback;
            try
            {
                object v = p[key];
                if (v is int) return (int)v;
                if (v is long) return (int)(long)v;
                if (v is double) return (int)Math.Round((double)v);
                if (v is decimal) return (int)Math.Round((decimal)v);
                int n;
                if (int.TryParse(Convert.ToString(v), out n)) return n;
                double d;
                if (double.TryParse(Convert.ToString(v), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out d)) return (int)Math.Round(d);
            }
            catch
            {
            }
            return fallback;
        }

        private static string Volume(Dictionary<string, object> p, out Dictionary<string, object> extra)
        {
            extra = null;
            string command = (GetString(p, "command") ?? "").Trim().ToLowerInvariant();
            int volume;
            bool muted;
            if (command.Length == 0 || command == "get")
            {
                CoreAudio.GetState(out volume, out muted);
            }
            else if (command == "set")
            {
                int level = GetInt(p, "level", -1);
                if (level < 0) throw new ActionFailedException("Не указан уровень громкости");
                if (level > 100) level = 100;
                CoreAudio.SetLevel(level, out volume, out muted);
            }
            else if (command == "mute")
            {
                CoreAudio.ToggleMute(out volume, out muted);
            }
            else
            {
                throw new ActionFailedException("Неизвестная команда громкости: " + command);
            }
            Dictionary<string, object> data = new Dictionary<string, object>();
            data["volume"] = volume;
            data["muted"] = muted;
            extra = data;
            return null;
        }

        private static Dictionary<string, int> BuildKeyMap()
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (char c = 'A'; c <= 'Z'; c++) d[c.ToString()] = (int)c;
            for (char c = '0'; c <= '9'; c++) d[c.ToString()] = (int)c;
            d["TAB"] = 0x09;
            d["ENTER"] = 0x0D;
            d["RETURN"] = 0x0D;
            d["ESC"] = 0x1B;
            d["ESCAPE"] = 0x1B;
            d["SPACE"] = 0x20;
            d["BACKSPACE"] = 0x08;
            d["BKSP"] = 0x08;
            d["DELETE"] = 0x2E;
            d["DEL"] = 0x2E;
            d["INSERT"] = 0x2D;
            d["INS"] = 0x2D;
            d["HOME"] = 0x24;
            d["END"] = 0x23;
            d["PAGEUP"] = 0x21;
            d["PGUP"] = 0x21;
            d["PAGEDOWN"] = 0x22;
            d["PGDN"] = 0x22;
            d["UP"] = 0x26;
            d["DOWN"] = 0x28;
            d["LEFT"] = 0x25;
            d["RIGHT"] = 0x27;
            d["PRINTSCREEN"] = 0x2C;
            d["PRTSC"] = 0x2C;
            d["PAUSE"] = 0x13;
            d["CAPSLOCK"] = 0x14;
            for (int i = 1; i <= 12; i++) d["F" + i] = 0x70 + (i - 1);
            d["MEDIA_PLAY"] = 0xB3;
            d["MEDIA_NEXT"] = 0xB0;
            d["MEDIA_PREV"] = 0xB1;
            d["MEDIA_STOP"] = 0xB2;
            d["VOLUME_UP"] = 0xAF;
            d["VOLUME_DOWN"] = 0xAE;
            d["VOLUME_MUTE"] = 0xAD;
            return d;
        }

        private static bool IsExtendedKey(int vk)
        {
            if (vk >= 0xAD && vk <= 0xB7) return true; // media and volume keys
            switch (vk)
            {
                case 0x21: // PageUp
                case 0x22: // PageDown
                case 0x23: // End
                case 0x24: // Home
                case 0x25: // Left
                case 0x26: // Up
                case 0x27: // Right
                case 0x28: // Down
                case 0x2D: // Insert
                case 0x2E: // Delete
                case 0x2C: // PrintScreen
                case 0x5B: // LWin
                case 0x5C: // RWin
                case 0x5D: // Apps
                case 0x90: // NumLock
                    return true;
            }
            return false;
        }

        private static int ResolveKey(string key, out bool extended)
        {
            if (string.IsNullOrEmpty(key)) throw new ActionFailedException("Не указана клавиша");
            key = key.Trim();
            if (key.Length == 1 && char.IsLetterOrDigit(key[0]))
            {
                extended = false;
                return (int)char.ToUpperInvariant(key[0]);
            }
            int vk;
            if (KeyMap.TryGetValue(key, out vk))
            {
                extended = IsExtendedKey(vk);
                return vk;
            }
            int parsed;
            if (int.TryParse(key, out parsed) && parsed >= 1 && parsed <= 254)
            {
                extended = IsExtendedKey(parsed);
                return parsed;
            }
            throw new ActionFailedException("Неизвестная клавиша: " + key);
        }

        private static string[] ParseMods(string mods)
        {
            if (string.IsNullOrEmpty(mods)) return new string[0];
            List<string> list = new List<string>();
            foreach (string part in mods.Split(','))
            {
                string m = part.Trim().ToLowerInvariant();
                if (m.Length > 0) list.Add(m);
            }
            return list.ToArray();
        }

        private static int ModifierVk(string mod)
        {
            switch (mod)
            {
                case "ctrl":
                case "control":
                    return 0x11;
                case "alt":
                    return 0x12;
                case "shift":
                    return 0x10;
                case "win":
                case "meta":
                    return 0x5B;
                default:
                    throw new ActionFailedException("Неизвестный модификатор: " + mod);
            }
        }

        private static bool PressHotkey(string[] mods, string keyName)
        {
            bool keyExtended;
            int keyVk = ResolveKey(keyName, out keyExtended);
            List<int> modVks = new List<int>();
            foreach (string mod in mods)
            {
                if (mod.Length == 0) continue;
                modVks.Add(ModifierVk(mod));
            }
            bool ok = true;
            foreach (int vk in modVks)
            {
                ok &= SendKeyEvent(vk, false, IsExtendedKey(vk));
                Thread.Sleep(15);
            }
            ok &= SendKeyEvent(keyVk, false, keyExtended);
            Thread.Sleep(35);
            ok &= SendKeyEvent(keyVk, true, keyExtended);
            Thread.Sleep(15);
            for (int i = modVks.Count - 1; i >= 0; i--)
            {
                ok &= SendKeyEvent(modVks[i], true, IsExtendedKey(modVks[i]));
                Thread.Sleep(12);
            }
            return ok;
        }

        private static bool TapKey(int vk, bool extended)
        {
            bool ok = SendKeyEvent(vk, false, extended);
            Thread.Sleep(30);
            ok &= SendKeyEvent(vk, true, extended);
            return ok;
        }

        private static bool SendKeyEvent(int vk, bool up, bool extended)
        {
            uint flags = 0;
            if (up) flags |= KEYEVENTF_KEYUP;
            if (extended) flags |= KEYEVENTF_EXTENDEDKEY;

            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].ki.wVk = (ushort)vk;
            inputs[0].ki.wScan = 0;
            inputs[0].ki.dwFlags = flags;
            inputs[0].ki.time = 0;
            inputs[0].ki.dwExtraInfo = IntPtr.Zero;

            uint sent = 0;
            try
            {
                sent = SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch
            {
                sent = 0;
            }
            if (sent == 0)
            {
                uint kbFlags = (extended ? KEYEVENTF_EXTENDEDKEY : 0u) | (up ? KEYEVENTF_KEYUP : 0u);
                keybd_event((byte)vk, 0, kbFlags, UIntPtr.Zero);
                return false;
            }
            return true;
        }

        private static string GetClassNameOf(IntPtr hwnd)
        {
            StringBuilder sb = new StringBuilder(256);
            GetClassName(hwnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static bool IsShellWindow(IntPtr hwnd)
        {
            string cls = GetClassNameOf(hwnd);
            return cls == "Progman"
                || cls == "WorkerW"
                || cls == "Shell_TrayWnd"
                || cls == "Shell_SecondaryTrayWnd"
                || cls == "Windows.UI.Core.CoreWindow"
                || cls == "MultitaskingViewFrame"
                || cls == "ForegroundStaging"
                || cls == "Xaml_WindowedPopupClass";
        }

        private static IntPtr RequireForeground()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) throw new ActionFailedException("Нет активного окна");
            if (IsShellWindow(hwnd)) throw new ActionFailedException("Сейчас активно окно рабочего стола");
            return hwnd;
        }

        private static string MinimizeForeground()
        {
            IntPtr hwnd = RequireForeground();
            if (!ShowWindow(hwnd, SW_MINIMIZE)) throw new ActionFailedException("Не удалось свернуть окно");
            return null;
        }

        private static string ToggleMaximizeForeground()
        {
            IntPtr hwnd = RequireForeground();
            if (IsZoomed(hwnd))
            {
                ShowWindow(hwnd, SW_RESTORE);
            }
            else
            {
                ShowWindow(hwnd, SW_MAXIMIZE);
            }
            return null;
        }

        private static string CloseForeground()
        {
            IntPtr hwnd = RequireForeground();
            if (!PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero))
                throw new ActionFailedException("Не удалось закрыть окно");
            return null;
        }

        private static string ShowDesktop()
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("Shell.Application");
                if (shellType != null)
                {
                    object shell = Activator.CreateInstance(shellType);
                    shellType.InvokeMember("ToggleDesktop", BindingFlags.InvokeMethod, null, shell, null);
                    Marshal.FinalReleaseComObject(shell);
                    return null;
                }
            }
            catch
            {
            }
            RequireInput(PressHotkey(new string[] { "win" }, "D"));
            return null;
        }

        private static string Power(string command)
        {
            switch ((command ?? "").Trim().ToLowerInvariant())
            {
                case "shutdown":
                    RunPowerTool("shutdown.exe", "/s /t 0 /f");
                    return "Выключение ПК…";
                case "restart":
                    RunPowerTool("shutdown.exe", "/r /t 0 /f");
                    return "Перезагрузка…";
                case "sleep":
                    RunPowerTool("rundll32.exe", "powrprof.dll,SetSuspendState 0,1,0");
                    return "Спящий режим…";
                default:
                    throw new ActionFailedException("Неизвестная команда питания: " + command);
            }
        }

        private static void RunPowerTool(string file, string args)
        {
            string overrideExe = Environment.GetEnvironmentVariable("PCDECK_POWER_EXE");
            string exe = string.IsNullOrEmpty(overrideExe) ? Path.Combine(Environment.SystemDirectory, file) : overrideExe;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                throw new ActionFailedException("Не удалось выполнить команду питания: " + ex.Message);
            }
        }

        private static string Media(string command)
        {
            switch ((command ?? "").Trim().ToLowerInvariant())
            {
                case "play_pause":
                case "play":
                    RequireInput(TapKey(0xB3, true));
                    return null;
                case "next":
                    RequireInput(TapKey(0xB0, true));
                    return null;
                case "prev":
                    RequireInput(TapKey(0xB1, true));
                    return null;
                case "stop":
                    RequireInput(TapKey(0xB2, true));
                    return null;
                case "volume_up":
                    RequireInput(TapKey(0xAF, true));
                    return null;
                case "volume_down":
                    RequireInput(TapKey(0xAE, true));
                    return null;
                case "mute":
                    RequireInput(TapKey(0xAD, true));
                    return null;
                default:
                    throw new ActionFailedException("Неизвестная медиакоманда: " + command);
            }
        }

        // ---------------- Windows & focus ----------------

        private static string GetWindowTitle(IntPtr hwnd, int len)
        {
            StringBuilder sb = new StringBuilder(len + 2);
            GetWindowText(hwnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static IntPtr FindWindowByMatch(string match)
        {
            if (string.IsNullOrEmpty(match) || match.Trim().Length == 0) return IntPtr.Zero;
            match = match.Trim();
            bool exeMatch = match.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
            string procNeedle = exeMatch ? match.Substring(0, match.Length - 4) : match;
            IntPtr found = IntPtr.Zero;

            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hWnd)) return true;
                int len = GetWindowTextLength(hWnd);
                if (len <= 0) return true;
                long exStyle = GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64();
                if ((exStyle & WS_EX_TOOLWINDOW) != 0) return true;

                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid == 0) return true;

                string procName = "";
                try
                {
                    procName = Process.GetProcessById((int)pid).ProcessName;
                }
                catch
                {
                }

                string title = GetWindowTitle(hWnd, len);
                bool matchProc = exeMatch
                    ? string.Equals(procName + ".exe", match, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(procName, procNeedle, StringComparison.OrdinalIgnoreCase);
                bool matchTitle = !exeMatch && title.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0;

                if (matchProc || matchTitle)
                {
                    found = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        public static bool FocusWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;
            if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
            else ShowWindow(hwnd, SW_SHOW);
            if (GetForegroundWindow() == hwnd) return true;

            uint dummyPid;
            IntPtr fg = GetForegroundWindow();
            uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out dummyPid) : 0;
            uint targetThread = GetWindowThreadProcessId(hwnd, out dummyPid);
            uint curThread = GetCurrentThreadId();

            bool aFg = false;
            bool aTarget = false;
            if (fgThread != 0 && fgThread != curThread) aFg = AttachThreadInput(curThread, fgThread, true);
            if (targetThread != 0 && targetThread != curThread) aTarget = AttachThreadInput(curThread, targetThread, true);

            try
            {
                SendKeyEvent(0x12, false, false);
                SendKeyEvent(0x12, true, false);
                BringWindowToTop(hwnd);
                SetForegroundWindow(hwnd);
                Thread.Sleep(60);
                if (GetForegroundWindow() != hwnd)
                {
                    SwitchToThisWindow(hwnd, true);
                    Thread.Sleep(120);
                }
            }
            finally
            {
                if (aTarget) AttachThreadInput(curThread, targetThread, false);
                if (aFg) AttachThreadInput(curThread, fgThread, false);
            }
            return GetForegroundWindow() == hwnd;
        }

        // ---------------- Discord ----------------

        private static IntPtr FindDiscordWindow()
        {
            IntPtr hwnd = FindWindowByMatch("Discord.exe");
            if (hwnd == IntPtr.Zero) hwnd = FindWindowByMatch("DiscordPTB.exe");
            if (hwnd == IntPtr.Zero) hwnd = FindWindowByMatch("DiscordCanary.exe");
            if (hwnd == IntPtr.Zero) hwnd = FindWindowByMatch("Discord");
            return hwnd;
        }

        // Discord не реагирует на Ctrl+Shift+M/D, когда его окно неактивно
        // (глобальные горячие клавиши у многих выключены). Поэтому на время
        // нажатия активируем окно Discord и возвращаем фокус обратно.
        private static string DiscordHotkey(string[] mods, string key)
        {
            IntPtr discord = FindDiscordWindow();
            IntPtr fg = GetForegroundWindow();
            if (discord == IntPtr.Zero || discord == fg)
            {
                PressHotkey(mods, key);
                return null;
            }

            bool wasIconic = IsIconic(discord);
            if (!FocusWindow(discord))
            {
                PressHotkey(mods, key);
                return null;
            }
            Thread.Sleep(90);
            PressHotkey(mods, key);
            Thread.Sleep(80);

            bool restored = fg != IntPtr.Zero && fg != discord && IsWindow(fg) && FocusWindow(fg);
            if (wasIconic && restored) ShowWindow(discord, SW_MINIMIZE);
            return null;
        }

        // ---------------- App-targeted hotkey ----------------

        // Активирует окно выбранной программы, отправляет туда сочетание клавиш
        // и возвращает фокус на прежнее окно (свёрнутое окно цели снова сворачивает).
        private static string AppHotkey(Dictionary<string, object> p)
        {
            string window = GetString(p, "window").Trim();
            if (window.Length == 0) throw new ActionFailedException("Не указана программа или окно");
            string[] mods = ParseMods(GetString(p, "mods"));
            string key = GetString(p, "key");

            IntPtr target = FindWindowByMatch(window);
            if (target == IntPtr.Zero)
                throw new ActionFailedException("Окно «" + window + "» не найдено. Запустите программу или проверьте название в настройках кнопки.");

            IntPtr fg = GetForegroundWindow();
            if (target == fg)
            {
                RequireInput(PressHotkey(mods, key));
                return null;
            }

            bool wasIconic = IsIconic(target);
            if (!FocusWindow(target))
                throw new ActionFailedException("Не удалось переключиться на окно «" + window + "»");

            bool sent = false;
            try
            {
                Thread.Sleep(90);
                sent = PressHotkey(mods, key);
                Thread.Sleep(80);
            }
            finally
            {
                bool restored = fg != IntPtr.Zero && fg != target && IsWindow(fg) && FocusWindow(fg);
                if (wasIconic && restored) ShowWindow(target, SW_MINIMIZE);
            }
            RequireInput(sent);
            return null;
        }

        private static string DiscordFocus()
        {
            IntPtr hwnd = FindDiscordWindow();
            if (hwnd == IntPtr.Zero)
            {
                LaunchDiscord();
                for (int i = 0; i < 28; i++)
                {
                    Thread.Sleep(250);
                    hwnd = FindDiscordWindow();
                    if (hwnd != IntPtr.Zero)
                    {
                        FocusWindow(hwnd);
                        return "Discord запускается…";
                    }
                }
                return "Discord запускается…";
            }
            if (!FocusWindow(hwnd)) throw new ActionFailedException("Не удалось переключиться на окно Discord");
            return null;
        }

        private static void LaunchDiscord()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] bases = new string[] { "Discord", "DiscordPTB", "DiscordCanary" };

            foreach (string baseName in bases)
            {
                string dir = Path.Combine(local, baseName);
                if (!Directory.Exists(dir)) continue;

                string[] appDirs = Directory.GetDirectories(dir, "app-*");
                Array.Sort(appDirs, delegate(string a, string b)
                {
                    return Directory.GetLastWriteTimeUtc(b).CompareTo(Directory.GetLastWriteTimeUtc(a));
                });
                foreach (string appDir in appDirs)
                {
                    string exe = Path.Combine(appDir, baseName + ".exe");
                    if (File.Exists(exe))
                    {
                        StartDetached(exe, "", appDir);
                        return;
                    }
                }
                string update = Path.Combine(dir, "Update.exe");
                if (File.Exists(update))
                {
                    StartDetached(update, "--processStart " + baseName + ".exe", dir);
                    return;
                }
            }

            string[] roots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
            };
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                string[] shortcuts = Directory.GetFiles(root, "*Discord*.lnk", SearchOption.AllDirectories);
                if (shortcuts.Length > 0)
                {
                    StartDetached(shortcuts[0], "", Path.GetDirectoryName(shortcuts[0]));
                    return;
                }
            }
            throw new ActionFailedException("Discord не найден. Установите Discord или создайте кнопку «Запустить программу» с нужным путём.");
        }

        // ---------------- Launching programs ----------------

        private static void StartDetached(string file, string args, string workDir)
        {
            ProcessStartInfo psi = new ProcessStartInfo(file, args);
            psi.UseShellExecute = true;
            if (!string.IsNullOrEmpty(workDir) && Directory.Exists(workDir)) psi.WorkingDirectory = workDir;
            Process.Start(psi);
        }

        private static void RunProcess(string file, string args)
        {
            try
            {
                StartDetached(file, args, "");
            }
            catch (Exception ex)
            {
                throw new ActionFailedException("Не удалось запустить «" + file + "»: " + ex.Message);
            }
        }

        private static string RunFromParams(Dictionary<string, object> p)
        {
            string target = GetString(p, "target").Trim();
            string args = GetString(p, "args");
            string window = GetString(p, "window").Trim();
            if (target.Length == 0) throw new ActionFailedException("Не указана программа, файл или ссылка");

            target = Environment.ExpandEnvironmentVariables(target.Trim('"'));
            if (window.Length > 0)
            {
                IntPtr existing = FindWindowByMatch(window);
                if (existing != IntPtr.Zero && FocusWindow(existing)) return null;
            }

            string workDir = "";
            Uri uri;
            bool isUri = Uri.TryCreate(target, UriKind.Absolute, out uri) && !uri.IsFile;
            if (!isUri && File.Exists(target))
            {
                string full = Path.GetFullPath(target);
                workDir = Path.GetDirectoryName(full);
            }
            try
            {
                StartDetached(target, args ?? "", workDir);
            }
            catch (Exception ex)
            {
                throw new ActionFailedException("Не удалось запустить «" + target + "»: " + ex.Message);
            }

            if (window.Length > 0)
            {
                for (int i = 0; i < 14; i++)
                {
                    Thread.Sleep(250);
                    IntPtr h = FindWindowByMatch(window);
                    if (h != IntPtr.Zero)
                    {
                        FocusWindow(h);
                        break;
                    }
                }
            }
            return null;
        }
    }
}
