using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace PcDeck
{
    static class Program
    {
        private const uint ATTACH_PARENT_PROCESS = 0xFFFFFFFF;

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(uint dwProcessId);

        [STAThread]
        static void Main(string[] args)
        {
            bool console = false;
            ServerConfig cfg = ServerConfig.LoadOrCreate();
            Themes.Apply(cfg.Theme);

            foreach (string a in args)
            {
                if (a == "--console" || a == "-c") console = true;
                if (a.StartsWith("--port="))
                {
                    int p;
                    if (int.TryParse(a.Substring(7), out p) && p >= 1024 && p <= 65535) cfg.Port = p;
                }
                if (a.StartsWith("--discovery-port="))
                {
                    int p;
                    if (int.TryParse(a.Substring(17), out p) && p >= 1024 && p <= 65535) cfg.DiscoveryPort = p;
                }
                if (a.StartsWith("--web-port="))
                {
                    int p;
                    if (int.TryParse(a.Substring(11), out p) && p >= 1024 && p <= 65535) cfg.WebPort = p;
                }
                if (a == "--no-web") cfg.WebPort = 0;
            }

            ThreadPool.QueueUserWorkItem(delegate { SelfUpdater.CleanupLeftovers(); });

            if (console)
            {
                RunConsole(cfg);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                AutoStart.HealMissingTarget();
                TrayContext ctx = new TrayContext(cfg);
                Application.Run(ctx);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Критическая ошибка PC Deck Server:\n" + ex.Message, "PC Deck Server",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void RunConsole(ServerConfig cfg)
        {
            // GUI-subsystem exe: borrow the launching terminal for --console output.
            try { AttachConsole(ATTACH_PARENT_PROCESS); } catch { }
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }
            List<string> ips = NetInfo.GetLocalIPv4();
            DeckServer server = new DeckServer(cfg);
            WebServer web = new WebServer(cfg);
            server.ThemeSetter = delegate(string id, string source)
            {
                ThemePalette palette = Themes.Find(id);
                if (palette == null) return false;
                if (palette.Id != Themes.CurrentId)
                {
                    Themes.Apply(palette.Id);
                    cfg.Theme = palette.Id;
                    try { cfg.Save(); } catch { }
                    try { System.Threading.ThreadPool.QueueUserWorkItem(delegate { server.BroadcastTheme(); }); } catch { }
                }
                try { Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  Тема изменена: " + palette.Name + " — " + source); } catch { }
                return true;
            };
            web.ThemeSetter = server.ThemeSetter;
            web.ProgramsBroadcaster = delegate
            {
                try { System.Threading.ThreadPool.QueueUserWorkItem(delegate { server.BroadcastPrograms(); }); } catch { }
            };
            ManualResetEvent exit = new ManualResetEvent(false);
            try
            {
                Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs e)
                {
                    e.Cancel = true;
                    exit.Set();
                };
            }
            catch
            {
            }
            try
            {
                server.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Не удалось запустить сервер: " + ex.Message);
                Environment.ExitCode = 1;
                return;
            }
            web.Start();

            Console.WriteLine("PC Deck Server " + UpdateChecker.CurrentVersion);
            Console.WriteLine("IP: " + (ips.Count > 0 ? string.Join(", ", ips.ToArray()) : "не определён") + "  порт: " + cfg.Port);
            if (web.Active)
            {
                Console.WriteLine("Веб-пульт для телефона (iPhone/браузер): http://" + (ips.Count > 0 ? ips[0] : "localhost") + ":" + web.ActualPort + "/");
            }
            else if (cfg.WebPort > 0)
            {
                Console.WriteLine("Веб-пульт не запущен: порты " + cfg.WebPort + "–" + Math.Min(cfg.WebPort + 9, 65535) + " заняты");
            }
            Console.WriteLine("Код подключения: " + cfg.Token);
            Console.WriteLine("Для выхода нажмите Ctrl+C.");
            Console.WriteLine();

            server.LogMessage += delegate(string text)
            {
                Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + text);
            };
            web.LogMessage += delegate(string text)
            {
                Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + text);
            };
            ThreadPool.QueueUserWorkItem(delegate
            {
                Thread.Sleep(1200);
                UpdateInfo info = UpdateChecker.Check();
                if (info != null && info.Ok && info.Available)
                {
                    try
                    {
                        Console.WriteLine("Доступна новая версия PC Deck " + info.Version + ": " + info.Url);
                    }
                    catch
                    {
                    }
                }
            });
            exit.WaitOne();
            web.Stop();
            server.Stop();
            Console.WriteLine("Сервер остановлен.");
        }
    }
}
