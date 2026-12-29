using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PcDeck
{
    public static class AutoStart
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ValueName = "PCDeck";

        public static string ExecutablePath
        {
            get
            {
                try { return Application.ExecutablePath; }
                catch { return ""; }
            }
        }

        public static string Command
        {
            get
            {
                string exe = ExecutablePath;
                return string.IsNullOrEmpty(exe) ? "" : "\"" + exe + "\"";
            }
        }

        public static string ReadCommand()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return "";
                    string value = key.GetValue(ValueName) as string;
                    return value == null ? "" : value.Trim();
                }
            }
            catch
            {
                return "";
            }
        }

        public static bool IsEnabled
        {
            get { return ReadCommand().Length > 0; }
        }

        public static bool Enable()
        {
            string cmd = Command;
            if (cmd.Length == 0) return false;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null) return false;
                    key.SetValue(ValueName, cmd, RegistryValueKind.String);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool Disable()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return true;
                    if (key.GetValue(ValueName) != null) key.DeleteValue(ValueName, false);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enabled)
        {
            return enabled ? Enable() : Disable();
        }

        // If autostart is on but its executable is gone (program moved or deleted),
        // repoint the value to the running copy so Windows can still start PC Deck.
        public static void HealMissingTarget()
        {
            string cmd = ReadCommand();
            if (cmd.Length == 0) return;
            string target = ExtractExecutable(cmd);
            if (target.Length == 0) return;
            try
            {
                if (File.Exists(target)) return;
            }
            catch
            {
                return;
            }
            Enable();
        }

        private static string ExtractExecutable(string command)
        {
            string s = (command ?? "").Trim();
            if (s.Length == 0) return "";
            if (s[0] == '"')
            {
                int end = s.IndexOf('"', 1);
                return end > 1 ? s.Substring(1, end - 1) : "";
            }
            int sp = s.IndexOf(' ');
            return sp > 0 ? s.Substring(0, sp) : s;
        }
    }
}
