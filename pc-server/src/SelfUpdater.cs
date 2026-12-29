using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace PcDeck
{
    public static class SelfUpdater
    {
        public const string ApkFileName = "PCDeck.apk";
        private const int BufferSize = 32 * 1024;

        public static string ExecutablePath()
        {
            try { return Process.GetCurrentProcess().MainModule.FileName; }
            catch { return ""; }
        }

        private static string TempDir()
        {
            return Path.Combine(Path.GetTempPath(), "PCDeckUpdate");
        }

        public static bool CanSelfUpdate(UpdateInfo info)
        {
            if (info == null || !info.Available || info.ServerAsset == null || !info.ServerAsset.Usable) return false;
            string exe = ExecutablePath();
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return false;
            string dir = Path.GetDirectoryName(exe);
            return !string.IsNullOrEmpty(dir) && Directory.Exists(dir);
        }

        public static void CleanupLeftovers()
        {
            try
            {
                string exe = ExecutablePath();
                if (!string.IsNullOrEmpty(exe)) DeleteWithRetry(exe + ".old", 8, 250);
            }
            catch { }
            try
            {
                string tempDir = TempDir();
                if (Directory.Exists(tempDir))
                {
                    foreach (string f in Directory.GetFiles(tempDir))
                    {
                        if (f.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalSeconds < 60) continue;
                        TryDelete(f);
                    }
                }
            }
            catch { }
        }

        private static void DeleteWithRetry(string path, int attempts, int delayMs)
        {
            for (int i = 0; i < attempts; i++)
            {
                try
                {
                    if (!File.Exists(path)) return;
                    File.Delete(path);
                    return;
                }
                catch
                {
                    Thread.Sleep(delayMs);
                }
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        public static bool DownloadAndApply(UpdateInfo info, bool includeApk, Action<string, int> progress, out string summary, out string error)
        {
            summary = "";
            error = "";
            string exePath = ExecutablePath();
            if (string.IsNullOrEmpty(exePath))
            {
                error = "не удалось определить путь к программе";
                return false;
            }
            string exeDir = Path.GetDirectoryName(exePath);
            string version = info.Version;
            string tempDir = TempDir();
            string exeTmp = Path.Combine(tempDir, "PCDeck.Server.new.exe");
            string apkTmp = Path.Combine(tempDir, "PCDeck.apk.new");
            bool keepHelper = false;
            try
            {
                Directory.CreateDirectory(tempDir);
                TryDelete(exeTmp);
                TryDelete(apkTmp);

                string dlErr = DownloadAsset(info.ServerAsset, exeTmp, "Скачивание обновления " + version, progress);
                if (dlErr != null)
                {
                    error = dlErr;
                    return false;
                }

                bool apkReady = false;
                bool apkSaved = false;
                string apkWarning = "";
                if (includeApk && info.ApkAsset != null && info.ApkAsset.Usable)
                {
                    string apkErr = DownloadAsset(info.ApkAsset, apkTmp, "Скачивание " + ApkFileName, progress);
                    if (apkErr == null) apkReady = true;
                    else apkWarning = ApkFileName + " не скачан: " + apkErr;
                }

                if (progress != null) progress("Установка обновления…", 100);

                string oldPath = exePath + ".old";
                try { if (File.Exists(oldPath)) File.Delete(oldPath); } catch { }
                try
                {
                    File.Move(exePath, oldPath);
                }
                catch (Exception ex)
                {
                    error = "не удалось заменить файл программы: " + CleanError(ex) + ". Возможно, нет прав на запись в папку программы.";
                    return false;
                }
                try
                {
                    File.Copy(exeTmp, exePath, true);
                }
                catch (Exception ex)
                {
                    try { if (!File.Exists(exePath)) File.Move(oldPath, exePath); } catch { }
                    error = "не удалось записать новый файл программы: " + CleanError(ex);
                    return false;
                }

                if (apkReady)
                {
                    try
                    {
                        File.Copy(apkTmp, Path.Combine(exeDir, ApkFileName), true);
                        apkSaved = true;
                    }
                    catch (Exception ex) { apkWarning = ApkFileName + " не сохранён рядом с программой: " + CleanError(ex); }
                }

                try
                {
                    StartRestartHelper(exePath, oldPath, Process.GetCurrentProcess().Id);
                    keepHelper = true;
                }
                catch (Exception ex)
                {
                    try { if (File.Exists(exePath)) File.Delete(exePath); } catch { }
                    try { if (File.Exists(oldPath) && !File.Exists(exePath)) File.Move(oldPath, exePath); } catch { }
                    error = "не удалось запустить перезапуск программы: " + CleanError(ex);
                    return false;
                }

                if (!string.IsNullOrEmpty(info.Version) && !string.IsNullOrEmpty(info.Body))
                {
                    WhatsNewStore.SavePending(info.Version, info.Body);
                }
                if (apkSaved && info.ApkAsset != null)
                {
                    ApkUpdateTracker.SavePending(info.Version, info.ApkAsset.Sha256);
                }

                summary = "Обновление " + version + " установлено.";
                if (apkReady && apkWarning.Length == 0) summary += " Новый " + ApkFileName + " сохранён рядом с программой.";
                if (apkWarning.Length > 0) summary += " Внимание: " + apkWarning + ".";
                summary += " Перезапуск…";
                return true;
            }
            catch (Exception ex)
            {
                error = CleanError(ex);
                return false;
            }
            finally
            {
                TryDelete(exeTmp);
                TryDelete(apkTmp);
                if (!keepHelper) TryDelete(Path.Combine(tempDir, "restart.cmd"));
            }
        }

        public static bool DownloadApk(UpdateAsset asset, Action<string, int> progress, out string apkPath, out string error)
        {
            apkPath = "";
            error = "";
            if (asset == null || !asset.Usable)
            {
                error = "ссылка на " + ApkFileName + " недоступна";
                return false;
            }
            string exePath = ExecutablePath();
            if (string.IsNullOrEmpty(exePath))
            {
                error = "не удалось определить путь к программе";
                return false;
            }
            string exeDir = Path.GetDirectoryName(exePath);
            if (string.IsNullOrEmpty(exeDir) || !Directory.Exists(exeDir))
            {
                error = "папка программы недоступна";
                return false;
            }
            string tempDir = TempDir();
            string apkTmp = Path.Combine(tempDir, "PCDeck.download.apk");
            try
            {
                Directory.CreateDirectory(tempDir);
                TryDelete(apkTmp);
                string dlErr = DownloadAsset(asset, apkTmp, "Скачивание " + ApkFileName, progress);
                if (dlErr != null)
                {
                    error = dlErr;
                    return false;
                }
                if (progress != null) progress("Сохранение " + ApkFileName + "…", 100);
                string dest = Path.Combine(exeDir, ApkFileName);
                try
                {
                    File.Copy(apkTmp, dest, true);
                }
                catch (Exception ex)
                {
                    error = ApkFileName + " не сохранён рядом с программой: " + CleanError(ex);
                    return false;
                }
                apkPath = dest;
                return true;
            }
            catch (Exception ex)
            {
                error = CleanError(ex);
                return false;
            }
            finally
            {
                TryDelete(apkTmp);
            }
        }

        private static string DownloadAsset(UpdateAsset asset, string destPath, string label, Action<string, int> progress)
        {
            try
            {
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
                if (File.Exists(destPath)) File.Delete(destPath);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(asset.Url);
                req.Method = "GET";
                req.Timeout = 15000;
                req.ReadWriteTimeout = 15000;
                req.UserAgent = "PCDeck-Server/" + UpdateChecker.CurrentVersion;
                req.Accept = "application/octet-stream";
                using (WebResponse resp = req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (SHA256 sha = SHA256.Create())
                {
                    long total = resp.ContentLength;
                    if (total <= 0) total = asset.Size;
                    long received = 0;
                    byte[] buf = new byte[BufferSize];
                    int lastPct = -1;
                    int lastTick = Environment.TickCount;
                    if (progress != null) progress(label + "… 0%", 0);
                    int n;
                    while ((n = stream.Read(buf, 0, buf.Length)) > 0)
                    {
                        fs.Write(buf, 0, n);
                        sha.TransformBlock(buf, 0, n, buf, 0);
                        received += n;
                        if (progress != null && total > 0)
                        {
                            int pct = (int)Math.Min(99, received * 100 / total);
                            int now = Environment.TickCount;
                            if (pct != lastPct && (now - lastTick >= 120 || pct >= 99 || pct == 0))
                            {
                                lastPct = pct;
                                lastTick = now;
                                progress(label + "… " + pct + "%", pct);
                            }
                        }
                    }
                    sha.TransformFinalBlock(new byte[0], 0, 0);
                    if (asset.Size > 0 && received != asset.Size)
                    {
                        return "размер файла не совпадает с ожидаемым (" + received + " из " + asset.Size + " байт)";
                    }
                    string hash = ToHex(sha.Hash);
                    if (!string.Equals(hash, asset.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        return "контрольная сумма SHA-256 не совпадает";
                    }
                    if (progress != null) progress(label + "… 100%", 100);
                    return null;
                }
            }
            catch (Exception ex)
            {
                return CleanError(ex);
            }
        }

        private static void StartRestartHelper(string exePath, string oldPath, int pid)
        {
            string tempDir = TempDir();
            Directory.CreateDirectory(tempDir);
            string cmdPath = Path.Combine(tempDir, "restart.cmd");
            string exeDir = Path.GetDirectoryName(exePath);
            StringBuilder argLine = new StringBuilder();
            string[] argv = Environment.GetCommandLineArgs();
            for (int i = 1; i < argv.Length; i++)
            {
                argLine.Append(' ');
                argLine.Append(QuoteArg(argv[i]));
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 65001 >nul");
            sb.AppendLine(":wait");
            sb.AppendLine("tasklist /FI \"PID eq " + pid + "\" /NH 2>nul | find \"" + pid + "\" >nul");
            sb.AppendLine("if errorlevel 1 goto go");
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            sb.AppendLine("goto wait");
            sb.AppendLine(":go");
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            sb.AppendLine("start \"\" /D \"" + exeDir + "\" \"" + exePath + "\"" + argLine.ToString());
            sb.AppendLine("del /f /q \"" + oldPath + "\" >nul 2>&1");
            sb.AppendLine("(goto) 2>nul & del \"%~f0\"");
            File.WriteAllText(cmdPath, sb.ToString(), new UTF8Encoding(false));

            // CreateProcess with inheritHandles=false: .NET Framework sockets are inheritable,
            // and a child that inherited listener handles would keep the old ports busy after restart.
            string cmdExe = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            StringBuilder cmdLine = new StringBuilder();
            cmdLine.Append('"').Append(cmdExe).Append("\" /d /c \"").Append(cmdPath).Append('"');
            STARTUPINFOW si = new STARTUPINFOW();
            si.cb = Marshal.SizeOf(typeof(STARTUPINFOW));
            PROCESS_INFORMATION pi;
            const uint CREATE_NO_WINDOW = 0x08000000;
            if (!CreateProcessW(cmdExe, cmdLine, IntPtr.Zero, IntPtr.Zero, false, CREATE_NO_WINDOW, IntPtr.Zero, tempDir, ref si, out pi))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            CloseHandle(pi.hThread);
            CloseHandle(pi.hProcess);
        }

        private static string QuoteArg(string arg)
        {
            if (arg.Length > 0 && arg.IndexOfAny(new char[] { ' ', '\t', '"' }) < 0) return arg;
            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                    continue;
                }
                if (backslashes > 0)
                {
                    sb.Append('\\', backslashes);
                    backslashes = 0;
                }
                sb.Append(c);
            }
            if (backslashes > 0) sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct STARTUPINFOW
        {
            public int cb;
            public IntPtr lpReserved;
            public IntPtr lpDesktop;
            public IntPtr lpTitle;
            public int dwX;
            public int dwY;
            public int dwXSize;
            public int dwYSize;
            public int dwXCountChars;
            public int dwYCountChars;
            public int dwFillAttribute;
            public int dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public int dwProcessId;
            public int dwThreadId;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcessW(string appName, StringBuilder cmdLine, IntPtr procAttr, IntPtr threadAttr,
            bool inheritHandles, uint creationFlags, IntPtr env, string currentDir, ref STARTUPINFOW si, out PROCESS_INFORMATION pi);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        private static string ToHex(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        private static string CleanError(Exception ex)
        {
            WebException we = ex as WebException;
            if (we != null)
            {
                HttpWebResponse hr = we.Response as HttpWebResponse;
                if (hr != null) return "HTTP " + (int)hr.StatusCode + " " + hr.StatusDescription;
            }
            return ex.Message;
        }
    }
}
