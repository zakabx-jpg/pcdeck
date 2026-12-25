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
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetConsoleWindow();

        [DllImport("kernel32.dll")]
        private static extern uint GetConsoleProcessList(uint[] processList, uint processCount);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [STAThread]
        static void Main(string[] args)
        {
            bool console = false;
            ServerConfig cfg = ServerConfig.LoadOrCreate();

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

            if (console)
            {
                RunConsole(cfg);
                return;
            }

            // Hide the console only when this process owns it (double-click launch).
            try
            {
                uint[] list = new uint[4];
                uint count = GetConsoleProcessList(list, (uint)list.Length);
                if (count == 1)
                {
                    IntPtr hwnd = GetConsoleWindow();
                    if (hwnd != IntPtr.Zero) ShowWindow(hwnd, 0);
                }
            }
            catch
            {
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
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
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }
            List<string> ips = NetInfo.GetLocalIPv4();
            DeckServer server = new DeckServer(cfg);
            WebServer web = new WebServer(cfg);
            ManualResetEvent exit = new ManualResetEvent(false);
            Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs e)
            {
                e.Cancel = true;
                exit.Set();
            };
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
