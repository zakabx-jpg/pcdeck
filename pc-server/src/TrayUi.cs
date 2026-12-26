using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

namespace PcDeck
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(5, 7, 10);
        public static readonly Color Card = Color.FromArgb(13, 17, 22);
        public static readonly Color CardHi = Color.FromArgb(17, 22, 29);
        public static readonly Color Field = Color.FromArgb(11, 15, 20);
        public static readonly Color LogBg = Color.FromArgb(6, 9, 13);
        public static readonly Color Text = Color.FromArgb(243, 246, 248);
        public static readonly Color Text2 = Color.FromArgb(152, 163, 175);
        public static readonly Color Muted = Color.FromArgb(95, 107, 119);
        public static readonly Color Accent = Color.FromArgb(106, 211, 255);
        public static readonly Color Accent2 = Color.FromArgb(46, 159, 230);
        public static readonly Color OnAccent = Color.FromArgb(4, 18, 28);
        public static readonly Color Lime = Color.FromArgb(168, 240, 106);
        public static readonly Color Amber = Color.FromArgb(255, 194, 102);
        public static readonly Color Danger = Color.FromArgb(255, 107, 107);
        public static readonly Color LogText = Color.FromArgb(170, 182, 194);
        public static readonly Color Line = Color.FromArgb(19, 255, 255, 255);
        public static readonly Color Line2 = Color.FromArgb(36, 255, 255, 255);

        public const string MonoFamily = "Consolas";

        public static Font Mono(float size, FontStyle style)
        {
            return new Font(MonoFamily, size, style);
        }
    }

    internal static class IconFactory
    {
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Icon CreateAppIcon(int size)
        {
            using (Bitmap bmp = new Bitmap(size, size))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    RectangleF rect = new RectangleF(0, 0, size - 0.01f, size - 0.01f);
                    using (GraphicsPath path = RoundedRect(rect, size * 0.24f))
                    using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, size, size),
                        Color.FromArgb(0x66, 0xD4, 0xFF), Color.FromArgb(0x2B, 0x7F, 0xD4), 45f))
                    {
                        g.FillPath(brush, path);
                    }
                    float scale = size / 108f;
                    using (SolidBrush white = new SolidBrush(Color.White))
                    {
                        int[] xs = new int[] { 35, 49, 63 };
                        int[] ys = new int[] { 40, 58 };
                        foreach (int y in ys)
                        {
                            foreach (int x in xs)
                            {
                                g.FillRectangle(white, x * scale, y * scale, 10 * scale, 10 * scale);
                            }
                        }
                    }
                }
                IntPtr h = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(h))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(h);
                }
            }
        }
    }

    internal enum MonoButtonKind
    {
        Accent,
        Neutral,
        Danger
    }

    internal class MonoButton : Control
    {
        public MonoButtonKind Kind;

        private bool hover;

        public MonoButton(MonoButtonKind kind)
        {
            Kind = kind;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Font = Theme.Mono(8.5f, FontStyle.Bold);
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
            TabStop = false;
            TextChanged += delegate { Invalidate(); };
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled) { hover = false; Cursor = Cursors.Default; }
            else Cursor = Cursors.Hand;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill, border, text;
            if (!Enabled)
            {
                fill = Color.FromArgb(6, 255, 255, 255);
                border = Theme.Line;
                text = Theme.Muted;
            }
            else if (Kind == MonoButtonKind.Accent)
            {
                fill = hover ? Color.FromArgb(36, 106, 211, 255) : Color.FromArgb(22, 106, 211, 255);
                border = Color.FromArgb(hover ? 160 : 96, 106, 211, 255);
                text = Theme.Accent;
            }
            else if (Kind == MonoButtonKind.Danger)
            {
                fill = hover ? Color.FromArgb(30, 255, 107, 107) : Color.FromArgb(12, 255, 107, 107);
                border = Color.FromArgb(hover ? 140 : 78, 255, 107, 107);
                text = Theme.Danger;
            }
            else
            {
                fill = hover ? Color.FromArgb(22, 255, 255, 255) : Color.FromArgb(9, 255, 255, 255);
                border = Theme.Line2;
                text = hover ? Theme.Text : Theme.Text2;
            }
            using (GraphicsPath path = IconFactory.RoundedRect(r, 11f))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = new Pen(border, 1f)) g.DrawPath(p, path);
            }
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(text))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(Text, Font, tb, new RectangleF(0, 0.5f, Width, Height), sf);
            }
        }
    }

    internal class BufferedListBox : ListBox
    {
        public BufferedListBox()
        {
            DoubleBuffered = true;
        }
    }

    public class TrayContext : ApplicationContext
    {
        private readonly ServerConfig config;
        private readonly DeckServer server;
        private readonly WebServer web;
        private readonly MainForm form;
        private readonly Icon icon;
        private NotifyIcon tray;
        private bool exiting;
        private bool balloonShown;
        private Timer updateTimer;
        private bool updateChecking;
        private bool updateFound;
        private string balloonUrl;
        private bool balloonSelfUpdate;
        private UpdateInfo pendingUpdate;
        private bool updating;
        private bool updatePromptOpen;
        private ToolStripMenuItem askOnCloseItem;

        public TrayContext(ServerConfig cfg)
        {
            config = cfg;
            icon = IconFactory.CreateAppIcon(32);
            server = new DeckServer(cfg);
            web = new WebServer(cfg);
            form = new MainForm(cfg);
            form.Icon = icon;

            server.LogMessage += delegate(string text) { form.AppendLog(text); };
            web.LogMessage += delegate(string text) { form.AppendLog(text); };
            server.AuthCountChanged += delegate(int n) { UpdateAuthCount(); };
            web.AuthCountChanged += delegate(int n) { UpdateAuthCount(); };
            form.ProgramsChanged += delegate
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { server.BroadcastPrograms(); });
            };
            form.FormClosing += OnFormClosing;
            form.UpdateRequested += delegate { BeginSelfUpdate(); };

            try
            {
                server.Start();
            }
            catch (Exception ex)
            {
                exiting = true;
                MessageBox.Show(
                    "Не удалось запустить сервер на порту " + cfg.Port + ".\n\n" + ex.Message +
                    "\n\nВозможно, программа уже запущена или порт занят другой программой.",
                    "PC Deck Server", MessageBoxButtons.OK, MessageBoxIcon.Error);
                form.Dispose();
                icon.Dispose();
                ExitThread();
                return;
            }

            web.Start();
            form.UpdateWebAddress(web.Active ? web.ActualPort : 0);

            List<string> ips = NetInfo.GetLocalIPv4();
            form.AppendLog("IP компьютера: " + (ips.Count > 0 ? string.Join(", ", ips.ToArray()) : "не определён"));
            form.AppendLog("Ожидание подключения телефона…");

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowItemToolTips = true;
            menu.Items.Add("Открыть окно", null, delegate { ShowForm(); });
            menu.Items.Add("Скопировать код подключения", null, delegate { CopyToken(); });
            if (web.Active)
            {
                menu.Items.Add("Открыть веб-пульт в браузере", null, delegate { OpenWebUi(); });
            }
            if (!IsAdministrator())
            {
                menu.Items.Add("Перезапустить от администратора", null, delegate { RestartElevated(); });
            }
            menu.Items.Add("Проверить обновления", null, delegate { StartUpdateCheck(true); });
            menu.Items.Add(new ToolStripSeparator());
            askOnCloseItem = new ToolStripMenuItem("Спрашивать при закрытии");
            askOnCloseItem.Checked = config.CloseAction == ServerConfig.CloseAsk;
            askOnCloseItem.ToolTipText = "Спрашивать при закрытии окна: свернуть в трей или закрыть программу. Если снять галочку, крестик будет сразу сворачивать окно в трей.";
            askOnCloseItem.Click += delegate { ToggleAskOnClose(); };
            menu.Items.Add(askOnCloseItem);
            menu.Items.Add("Выход", null, delegate { ExitApp(); });

            tray = new NotifyIcon();
            tray.Icon = icon;
            tray.Text = "PC Deck Server · порт " + cfg.Port;
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowForm(); };
            tray.BalloonTipClicked += delegate { OnBalloonClick(); };
            tray.Visible = true;

            form.Show();
            form.Activate();
            StartUpdateChecks();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (exiting) return;
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (config.CloseAction == ServerConfig.CloseTray)
                {
                    HideToTray();
                    return;
                }
                if (config.CloseAction == ServerConfig.CloseExit)
                {
                    ExitApp();
                    return;
                }
                int choice;
                bool remember;
                using (CloseChoiceDialog dlg = new CloseChoiceDialog())
                {
                    dlg.Icon = icon;
                    dlg.ShowDialog(form);
                    if (dlg.DialogResult != DialogResult.OK) return;
                    choice = dlg.Choice;
                    remember = dlg.Remember;
                }
                if (remember)
                {
                    config.SetCloseAction(choice == CloseChoiceDialog.ChoiceExit ? ServerConfig.CloseExit : ServerConfig.CloseTray);
                    if (askOnCloseItem != null) askOnCloseItem.Checked = false;
                }
                if (choice == CloseChoiceDialog.ChoiceExit) ExitApp();
                else HideToTray();
                return;
            }
            exiting = true;
            StopUpdateTimer();
            server.Stop();
            web.Stop();
            if (tray != null) tray.Visible = false;
        }

        private void HideToTray()
        {
            form.Hide();
            if (!balloonShown && tray != null)
            {
                balloonShown = true;
                tray.ShowBalloonTip(2500, "PC Deck работает в трее",
                    "Сервер не остановлен. Код подключения: " + config.Token,
                    ToolTipIcon.Info);
            }
        }

        private void ToggleAskOnClose()
        {
            if (config.CloseAction == ServerConfig.CloseAsk)
            {
                config.SetCloseAction(ServerConfig.CloseTray);
            }
            else
            {
                config.SetCloseAction(ServerConfig.CloseAsk);
            }
            if (askOnCloseItem != null) askOnCloseItem.Checked = config.CloseAction == ServerConfig.CloseAsk;
        }

        private void StartUpdateChecks()
        {
            updateTimer = new Timer();
            updateTimer.Interval = 6 * 60 * 60 * 1000;
            updateTimer.Tick += delegate { StartUpdateCheck(false); };
            updateTimer.Start();
            StartUpdateCheck(false);
        }

        private void StopUpdateTimer()
        {
            if (updateTimer != null)
            {
                try { updateTimer.Stop(); } catch { }
            }
        }

        private void StartUpdateCheck(bool manual)
        {
            if (exiting) return;
            if (updating) return;
            if (updateChecking) return;
            if (updateFound && !manual) return;
            updateChecking = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (!manual) System.Threading.Thread.Sleep(1200);
                    UpdateInfo info = UpdateChecker.Check();
                    if (!form.IsDisposed)
                    {
                        try { form.BeginInvoke(new Action<UpdateInfo, bool>(OnUpdateResult), info, manual); } catch { }
                    }
                }
                finally
                {
                    updateChecking = false;
                }
            });
        }

        private void OnUpdateResult(UpdateInfo info, bool manual)
        {
            if (exiting || form.IsDisposed || updating) return;
            if (info == null) info = new UpdateInfo();
            if (!info.Ok)
            {
                if (manual)
                {
                    form.AppendLog("Не удалось проверить обновления: " + info.Error);
                    ShowBalloon(null, false, "Не удалось проверить обновления",
                        "Проверьте подключение к интернету.", ToolTipIcon.Warning);
                }
                return;
            }
            if (info.Available)
            {
                updateFound = true;
                pendingUpdate = info;
                StopUpdateTimer();
                bool self = SelfUpdater.CanSelfUpdate(info);
                form.ShowUpdateBanner(info.Version, info.Url, self);
                if (self)
                {
                    form.AppendLog("Вышла новая версия " + info.Version + " — нажмите «Обновить» в окне программы или в трее");
                    ShowBalloon(info.Url, true, "Доступна новая версия PC Deck " + info.Version,
                        "Нажмите, чтобы скачать и установить обновление.", ToolTipIcon.Info);
                }
                else
                {
                    form.AppendLog("Вышла новая версия " + info.Version + ": " + info.Url);
                    ShowBalloon(info.Url, false, "Доступна новая версия PC Deck " + info.Version,
                        "Нажмите, чтобы открыть страницу загрузки на GitHub.", ToolTipIcon.Info);
                }
            }
            else if (manual)
            {
                form.AppendLog("Обновлений нет: установлена последняя версия " + UpdateChecker.CurrentVersion);
                ShowBalloon(null, false, "Обновлений нет",
                    "Установлена последняя версия PC Deck " + UpdateChecker.CurrentVersion + ".", ToolTipIcon.Info);
            }
        }

        private void ShowBalloon(string url, bool selfUpdate, string title, string text, ToolTipIcon icon)
        {
            balloonUrl = url;
            balloonSelfUpdate = selfUpdate && url != null;
            if (tray == null) return;
            try { tray.ShowBalloonTip(url != null ? 8000 : 4000, title, text, icon); } catch { }
        }

        private void OnBalloonClick()
        {
            if (balloonSelfUpdate)
            {
                balloonSelfUpdate = false;
                BeginSelfUpdate();
            }
            else
            {
                OpenUrl(balloonUrl);
            }
        }

        private void BeginSelfUpdate()
        {
            if (exiting || updating || updatePromptOpen) return;
            UpdateInfo info = pendingUpdate;
            if (info == null || !SelfUpdater.CanSelfUpdate(info))
            {
                OpenUrl(info != null && !string.IsNullOrEmpty(info.Url) ? info.Url : UpdateChecker.ReleasesPageUrl);
                return;
            }
            bool includeApk = false;
            if (info.ApkAsset != null && info.ApkAsset.Usable)
            {
                updatePromptOpen = true;
                try
                {
                    using (UpdateApkDialog dlg = new UpdateApkDialog(info.Version))
                    {
                        dlg.Icon = icon;
                        if (form.Visible)
                        {
                            dlg.ShowDialog(form);
                        }
                        else
                        {
                            dlg.StartPosition = FormStartPosition.CenterScreen;
                            dlg.ShowDialog();
                        }
                        if (dlg.DialogResult != DialogResult.OK) return;
                        includeApk = dlg.IncludeApk;
                    }
                }
                finally
                {
                    updatePromptOpen = false;
                }
            }
            updating = true;
            balloonSelfUpdate = false;
            StopUpdateTimer();
            form.SetUpdateBusy(true, "Скачивание обновления " + info.Version + "… 0%", 0);
            form.AppendLog(includeApk
                ? "Загрузка обновления " + info.Version + " и " + SelfUpdater.ApkFileName + "…"
                : "Загрузка обновления " + info.Version + "…");
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string summary = "";
                string error = "";
                bool ok;
                try
                {
                    ok = SelfUpdater.DownloadAndApply(info, includeApk, delegate(string text, int pct)
                    {
                        if (!form.IsDisposed) form.SetUpdateProgress(text, pct);
                    }, out summary, out error);
                }
                catch (Exception ex)
                {
                    ok = false;
                    error = ex.Message;
                }
                if (form.IsDisposed) return;
                try
                {
                    if (ok) form.BeginInvoke(new Action<string>(OnSelfUpdateInstalled), summary);
                    else form.BeginInvoke(new Action<string>(OnSelfUpdateFailed), error);
                }
                catch { }
            });
        }

        private void OnSelfUpdateInstalled(string summary)
        {
            if (exiting) return;
            form.AppendLog(summary);
            ExitApp();
        }

        private void OnSelfUpdateFailed(string error)
        {
            if (exiting) return;
            updating = false;
            balloonSelfUpdate = false;
            form.SetUpdateFailed("Ошибка обновления — скачать с GitHub");
            form.AppendLog("Не удалось установить обновление: " + error);
            ShowBalloon(pendingUpdate != null && !string.IsNullOrEmpty(pendingUpdate.Url) ? pendingUpdate.Url : UpdateChecker.ReleasesPageUrl, false,
                "Не удалось установить обновление",
                "Скачайте новую версию вручную со страницы релиза на GitHub.", ToolTipIcon.Warning);
        }

        private void OpenUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            try { Process.Start(url); } catch { }
        }

        private void UpdateAuthCount()
        {
            form.UpdateAuthCount(server.AuthCount + web.AuthCount);
        }

        private void OpenWebUi()
        {
            if (!web.Active) return;
            try
            {
                Process.Start("http://localhost:" + web.ActualPort + "/");
            }
            catch
            {
            }
        }

        private void ShowForm()
        {
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            form.Show();
            form.Activate();
            form.BringToFront();
        }

        private void CopyToken()
        {
            try
            {
                Clipboard.SetText(config.Token);
                form.FlashCopied();
            }
            catch
            {
            }
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private void RestartElevated()
        {
            try
            {
                server.Stop();
                web.Stop();
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath);
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
            }
            catch
            {
                // UAC отклонён или запуск не удался — продолжаем работать как есть
                try { server.Start(); } catch { }
                web.Start();
                return;
            }
            ExitApp();
        }

        private void ExitApp()
        {
            exiting = true;
            StopUpdateTimer();
            server.Stop();
            web.Stop();
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
            }
            form.Close();
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (updateTimer != null)
                {
                    try { updateTimer.Stop(); updateTimer.Dispose(); } catch { }
                }
                if (web != null) web.Dispose();
                if (server != null) server.Dispose();
                if (tray != null) tray.Dispose();
                if (icon != null) icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        private const int MarginX = 24;
        private const int CardW = 432;
        private const int ClientW = 480;
        private const int ClientH = 764;
        private const int Card1Top = 76;
        private const int Card1H = 152;
        private const int Card2Top = 240;
        private const int Card2H = 168;
        private const int ProgCaptionTop = 424;
        private const int ProgTop = 444;
        private const int ProgH = 140;
        private const int LogCaptionTop = 600;
        private const int LogTop = 620;
        private const int LogH = 118;
        private const int UpdateTop = 82;
        private const int UpdateH = 42;
        private const int UpdateShift = 52;
        private const int QrSize = 132;

        private static readonly string[][] LedDigits = new string[][]
        {
            new string[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
            new string[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
            new string[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
            new string[] { "01110", "10001", "00001", "00110", "00001", "10001", "01110" },
            new string[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
            new string[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
            new string[] { "01110", "10000", "11110", "10001", "10001", "10001", "01110" },
            new string[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
            new string[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
            new string[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" }
        };

        private readonly ServerConfig config;
        private readonly List<string> recentLogs = new List<string>();
        private readonly List<Font> ownedFonts = new List<Font>();
        private readonly Stopwatch animClock = Stopwatch.StartNew();

        private Font fCaption;
        private Font fSub;
        private Font fStatus;
        private Font fDevices;
        private Font fIp;
        private Font fWeb;
        private Font fHintNum;
        private Font fHint;
        private Font fBanner;
        private Font fName;
        private Font fPath;
        private Font fEmpty;
        private Font fEmoji;
        private Font fLog;

        private MonoButton btnCopy;
        private Timer copyTimer;
        private ListBox listPrograms;
        private MonoButton btnAddProgram;
        private MonoButton btnRemoveProgram;
        private TextBox txtLog;
        private Timer cursorTimer;
        private Timer backdropTimer;
        private ToolTip tips;
        private Bitmap backdropCache;
        private float animTime;

        private string ipText = "IP не определён";
        private string webText = "Веб-пульт запускается…";
        private Color webColor = Theme.Muted;
        private Bitmap qrBitmap;
        private int authCount;
        private int programsCount;
        private bool updateVisible;
        private bool updateHover;
        private bool updateSelfUpdate;
        private bool updateBusy;
        private int updateProgress = -1;
        private string updateUrl = "";
        private string updateText = "";
        private int contentShift;
        private bool cursorOn = true;

        public event Action ProgramsChanged;
        public event Action UpdateRequested;

        public MainForm(ServerConfig cfg)
        {
            config = cfg;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            SuspendLayout();
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            Text = "PC Deck Server";
            ClientSize = new Size(ClientW, ClientH);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Mono(9f, FontStyle.Regular);
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint, true);

            fCaption = Own(Theme.Mono(8.25f, FontStyle.Bold));
            fSub = Own(Theme.Mono(8.25f, FontStyle.Regular));
            fStatus = Own(Theme.Mono(8.75f, FontStyle.Bold));
            fDevices = Own(Theme.Mono(8.25f, FontStyle.Regular));
            fIp = Own(Theme.Mono(10f, FontStyle.Bold));
            fWeb = Own(Theme.Mono(9.25f, FontStyle.Bold));
            fHintNum = Own(Theme.Mono(8.25f, FontStyle.Bold));
            fHint = Own(Theme.Mono(8.25f, FontStyle.Regular));
            fBanner = Own(Theme.Mono(9f, FontStyle.Bold));
            fName = Own(Theme.Mono(9.75f, FontStyle.Bold));
            fPath = Own(Theme.Mono(8f, FontStyle.Regular));
            fEmpty = Own(Theme.Mono(9f, FontStyle.Regular));
            fEmoji = Own(new Font("Segoe UI Emoji", 12f));
            fLog = Own(Theme.Mono(9f, FontStyle.Regular));

            List<string> ips = NetInfo.GetLocalIPv4();
            if (ips.Count > 0) ipText = ips[0] + ":" + config.Port;

            btnCopy = new MonoButton(MonoButtonKind.Accent);
            btnCopy.Text = "КОПИРОВАТЬ";
            btnCopy.Size = new Size(116, 34);
            btnCopy.Click += delegate { CopyTokenFromUi(); };
            Controls.Add(btnCopy);

            listPrograms = new BufferedListBox();
            listPrograms.Size = new Size(412, 78);
            listPrograms.BackColor = Theme.Card;
            listPrograms.ForeColor = Theme.Text;
            listPrograms.BorderStyle = BorderStyle.None;
            listPrograms.DrawMode = DrawMode.OwnerDrawFixed;
            listPrograms.ItemHeight = 38;
            listPrograms.IntegralHeight = false;
            listPrograms.HorizontalScrollbar = false;
            listPrograms.TabStop = false;
            listPrograms.DrawItem += DrawProgramItem;
            listPrograms.SelectedIndexChanged += delegate { UpdateProgramButtons(); };
            listPrograms.HandleCreated += delegate { try { SetWindowTheme(listPrograms.Handle, "DarkMode_Explorer", null); } catch { } };
            Controls.Add(listPrograms);

            btnAddProgram = new MonoButton(MonoButtonKind.Accent);
            btnAddProgram.Text = "+  ДОБАВИТЬ ПРОГРАММУ…";
            btnAddProgram.Size = new Size(214, 36);
            btnAddProgram.Click += delegate { AddProgramsFromDialog(); };
            Controls.Add(btnAddProgram);

            btnRemoveProgram = new MonoButton(MonoButtonKind.Danger);
            btnRemoveProgram.Text = "УДАЛИТЬ";
            btnRemoveProgram.Size = new Size(182, 36);
            btnRemoveProgram.Enabled = false;
            btnRemoveProgram.Click += delegate { RemoveSelectedProgram(); };
            Controls.Add(btnRemoveProgram);

            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.BorderStyle = BorderStyle.None;
            txtLog.BackColor = Theme.LogBg;
            txtLog.ForeColor = Theme.LogText;
            txtLog.Font = fLog;
            txtLog.Size = new Size(408, 98);
            txtLog.TabStop = false;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.WordWrap = true;
            txtLog.HandleCreated += delegate { try { SetWindowTheme(txtLog.Handle, "DarkMode_Explorer", null); } catch { } };
            Controls.Add(txtLog);

            ToolTip tip = new ToolTip();
            tips = tip;
            tip.SetToolTip(btnCopy, "Скопировать код подключения в буфер обмена");
            tip.SetToolTip(btnAddProgram, "Выберите программу на этом компьютере — она появится кнопкой на телефоне и в веб-пульте.");
            tip.SetToolTip(listPrograms, "Кнопки, добавленные на компьютере. На телефоне они запускают выбранные программы.");
            tip.SetToolTip(txtLog, "Журнал сервера");

            LayoutControls();

            copyTimer = new Timer();
            copyTimer.Interval = 1500;
            copyTimer.Tick += delegate
            {
                copyTimer.Stop();
                btnCopy.Text = "КОПИРОВАТЬ";
            };

            cursorTimer = new Timer();
            cursorTimer.Interval = 560;
            cursorTimer.Tick += delegate
            {
                cursorOn = !cursorOn;
                Invalidate(new Rectangle(MarginX + 41 * 3 - 2, 16, 14, 25));
            };
            cursorTimer.Start();

            backdropTimer = new Timer();
            backdropTimer.Interval = 40;
            backdropTimer.Tick += delegate
            {
                if (!Visible || WindowState == FormWindowState.Minimized) return;
                animTime = (float)animClock.Elapsed.TotalSeconds;
                Invalidate();
            };
            backdropTimer.Start();

            ResumeLayout(false);
            PerformLayout();
            RefreshPrograms();
        }

        private Font Own(Font f)
        {
            ownedFonts.Add(f);
            return f;
        }

        private Rectangle UpdateBannerRect
        {
            get { return new Rectangle(MarginX, UpdateTop, CardW, UpdateH); }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(Handle, 19, ref on, sizeof(int));
                }
            }
            catch
            {
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (backdropTimer != null) { try { backdropTimer.Stop(); backdropTimer.Dispose(); } catch { } }
                if (cursorTimer != null) { try { cursorTimer.Stop(); cursorTimer.Dispose(); } catch { } }
                if (copyTimer != null) { try { copyTimer.Stop(); copyTimer.Dispose(); } catch { } }
                if (tips != null) { try { tips.Dispose(); } catch { } }
                if (backdropCache != null) { try { backdropCache.Dispose(); } catch { } backdropCache = null; }
                if (qrBitmap != null) { try { qrBitmap.Dispose(); } catch { } qrBitmap = null; }
                foreach (Font f in ownedFonts) { try { f.Dispose(); } catch { } }
                ownedFonts.Clear();
            }
            base.Dispose(disposing);
        }

        private void LayoutControls()
        {
            int dy = contentShift;
            if (btnCopy != null) btnCopy.Location = new Point(MarginX + 296, Card1Top + 58 + dy);
            if (listPrograms != null) listPrograms.Location = new Point(MarginX + 10, ProgTop + 8 + dy);
            if (btnAddProgram != null) btnAddProgram.Location = new Point(MarginX + 12, ProgTop + 92 + dy);
            if (btnRemoveProgram != null) btnRemoveProgram.Location = new Point(MarginX + 238, ProgTop + 92 + dy);
            if (txtLog != null) txtLog.Location = new Point(MarginX + 12, LogTop + 10 + dy);
        }

        // ---------- painting helpers ----------

        private static void DrawGlow(Graphics g, RectangleF rect, Color center)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(rect);
                using (PathGradientBrush pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = center;
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, center.R, center.G, center.B) };
                    pgb.CenterPoint = new PointF(rect.X + rect.Width * 0.56f, rect.Y + rect.Height * 0.34f);
                    g.FillPath(pgb, path);
                }
            }
        }

        private const int DotLevels = 40;

        private static readonly SolidBrush[] DotBrushes = CreateDotBrushes();

        private static SolidBrush[] CreateDotBrushes()
        {
            SolidBrush[] arr = new SolidBrush[DotLevels];
            for (int i = 0; i < DotLevels; i++)
            {
                float v = i / (float)(DotLevels - 1);
                float mix = v * v;
                int alpha = (int)Math.Round(13 + 122 * Math.Pow(v, 0.85));
                int r = (int)Math.Round(255 - 115 * mix);
                int gr = (int)Math.Round(255 - 35 * mix);
                arr[i] = new SolidBrush(Color.FromArgb(Math.Min(255, alpha), r, gr, 255));
            }
            return arr;
        }

        private static float DotPhase(int gx, int gy)
        {
            uint hsh = (uint)(gx * 374761393 + gy * 668265263);
            hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
            hsh ^= hsh >> 16;
            return (hsh & 1023u) * (6.2831853f / 1024f);
        }

        private void EnsureBackdropCache(int w, int h)
        {
            if (backdropCache != null && backdropCache.Width == w && backdropCache.Height == h) return;
            if (backdropCache != null) { try { backdropCache.Dispose(); } catch { } backdropCache = null; }
            Bitmap bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.Clear(Theme.Bg);
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                DrawGlow(bg, new RectangleF(w * 0.82f - 320f, -230f, 640f, 480f), Color.FromArgb(46, 52, 150, 255));
                DrawGlow(bg, new RectangleF(-190f, -170f, 440f, 380f), Color.FromArgb(18, 52, 150, 255));
            }
            backdropCache = bmp;
        }

        private void DrawBackdrop(Graphics g, int w, int h, float t)
        {
            EnsureBackdropCache(w, h);
            g.DrawImageUnscaled(backdropCache, 0, 0);
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            for (int gy = 0, y = 9; y < h; y += 18, gy++)
            {
                for (int gx = 0, x = 9; x < w; x += 18, gx++)
                {
                    float wa = (float)Math.Sin((x + y * 0.62f) * 0.054f - t * 1.15f);
                    float wb = (float)Math.Sin((x * 0.78f - y) * 0.047f + t * 0.85f);
                    float a = wa > 0f ? wa : 0f;
                    float b = wb > 0f ? wb : 0f;
                    float ca = a * a; ca *= ca; ca *= a;
                    float cb = b * b; cb *= cb; cb *= cb;
                    float tw = (float)Math.Sin(t * 2.1f + DotPhase(gx, gy));
                    float sp = tw > 0f ? tw : 0f; sp *= sp; sp *= sp; sp *= sp;
                    float breath = 0.5f + 0.5f * (float)Math.Sin(y * 0.05f + x * 0.012f + t * 0.5f);
                    float v = 0.80f * ca + 0.55f * cb + 0.66f * sp + 0.07f * breath;
                    if (v > 1f) v = 1f;
                    int li = (int)(v * (DotLevels - 1) + 0.5f);
                    if (li > 22)
                    {
                        g.FillRectangle(DotBrushes[6], x - 1, y - 1, 3, 3);
                        g.FillRectangle(DotBrushes[li], x, y, 1, 1);
                    }
                    else
                    {
                        g.FillRectangle(DotBrushes[li], x, y, 1, 1);
                    }
                }
            }
            g.SmoothingMode = old;
        }

        private static void DrawCard(Graphics g, Rectangle rect, float radius, int glowAlpha, Color fill)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = IconFactory.RoundedRect(new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                if (glowAlpha > 0)
                {
                    Region oldClip = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    Rectangle glowRect = new Rectangle(rect.X, rect.Y, rect.Width, 110);
                    using (LinearGradientBrush lg = new LinearGradientBrush(glowRect, Color.FromArgb(glowAlpha, 106, 211, 255), Color.FromArgb(0, 106, 211, 255), LinearGradientMode.Vertical))
                    {
                        g.FillRectangle(lg, glowRect);
                    }
                    g.Clip = oldClip;
                }
                using (Pen p = new Pen(Theme.Line, 1f)) g.DrawPath(p, path);
            }
            g.SmoothingMode = old;
        }

        private static float TrackedWidth(Graphics g, string text, Font font, float tracking)
        {
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                float total = 0f;
                for (int i = 0; i < text.Length; i++)
                {
                    total += g.MeasureString(text.Substring(i, 1), font, 1000, sf).Width + tracking;
                }
                return text.Length > 0 ? total - tracking : 0f;
            }
        }

        private static void DrawTracked(Graphics g, string text, Font font, Color color, float x, float y, float tracking)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                float cx = x;
                for (int i = 0; i < text.Length; i++)
                {
                    string s = text.Substring(i, 1);
                    g.DrawString(s, font, b, cx, y, sf);
                    cx += g.MeasureString(s, font, 1000, sf).Width + tracking;
                }
            }
        }

        private static void DrawTrackedRight(Graphics g, string text, Font font, Color color, float right, float y, float tracking)
        {
            float w = TrackedWidth(g, text, font, tracking);
            DrawTracked(g, text, font, color, right - w, y, tracking);
        }

        private static void DrawPlain(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                g.DrawString(text, font, b, x, y, sf);
            }
        }

        private static string FitText(Graphics g, string text, Font font, float maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return "";
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                if (g.MeasureString(text, font, 1000, sf).Width <= maxWidth) return text;
                string s = text;
                while (s.Length > 1)
                {
                    s = s.Substring(0, s.Length - 1);
                    if (g.MeasureString(s + "…", font, 1000, sf).Width <= maxWidth) return s + "…";
                }
                return "…";
            }
        }

        private static void DrawLedCode(Graphics g, string code, float x, float y, float pitch)
        {
            if (string.IsNullOrEmpty(code)) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float digitW = 5f * pitch;
            float gap = 6f;
            int n = Math.Min(6, code.Length);
            for (int i = 0; i < n; i++)
            {
                char ch = code[i];
                if (ch < '0' || ch > '9') continue;
                float dx = x + i * (digitW + gap);
                string[] pat = LedDigits[ch - '0'];
                for (int r = 0; r < 7; r++)
                {
                    for (int c = 0; c < 5; c++)
                    {
                        if (pat[r][c] != '1') continue;
                        float cx = dx + c * pitch + pitch / 2f;
                        float cy = y + r * pitch + pitch / 2f;
                        using (SolidBrush glow = new SolidBrush(Color.FromArgb(20, 130, 200, 255)))
                        {
                            g.FillEllipse(glow, cx - 4.4f, cy - 4.4f, 8.8f, 8.8f);
                        }
                    }
                }
            }
            for (int i = 0; i < n; i++)
            {
                char ch = code[i];
                if (ch < '0' || ch > '9') continue;
                float dx = x + i * (digitW + gap);
                string[] pat = LedDigits[ch - '0'];
                using (SolidBrush ghost = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                using (SolidBrush bright = new SolidBrush(Color.FromArgb(246, 250, 255)))
                {
                    for (int r = 0; r < 7; r++)
                    {
                        for (int c = 0; c < 5; c++)
                        {
                            float cx = dx + c * pitch + pitch / 2f;
                            float cy = y + r * pitch + pitch / 2f;
                            if (pat[r][c] == '1')
                            {
                                g.FillEllipse(bright, cx - 2.35f, cy - 2.35f, 4.7f, 4.7f);
                            }
                            else
                            {
                                g.FillEllipse(ghost, cx - 0.9f, cy - 0.9f, 1.8f, 1.8f);
                            }
                        }
                    }
                }
            }
            g.SmoothingMode = old;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            DrawBackdrop(g, w, h, animTime);

            // header: pixel wordmark + blinking cursor + subtitle
            PixelIcons.DrawWordmark(g, MarginX, 18f, 3, Theme.Text);
            if (cursorOn)
            {
                SmoothingMode old = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.None;
                using (SolidBrush cb = new SolidBrush(Theme.Accent))
                {
                    g.FillRectangle(cb, MarginX + 41 * 3, 18, 6, 21);
                }
                g.SmoothingMode = old;
            }
            DrawTracked(g, "ПУЛЬТ УПРАВЛЕНИЯ КОМПЬЮТЕРОМ С ТЕЛЕФОНА", fSub, Theme.Text2, MarginX, 48f, 1.1f);

            if (updateVisible) DrawUpdateBanner(g);

            int dy = contentShift;
            DrawCodeCard(g, dy);
            DrawInfoCard(g, dy);
            DrawProgCard(g, dy);
            DrawLogCard(g, dy);
        }

        private void DrawUpdateBanner(Graphics g)
        {
            Rectangle rect = UpdateBannerRect;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = IconFactory.RoundedRect(new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), 13f))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(rect,
                    Color.FromArgb(updateHover ? 40 : 28, 106, 211, 255), Color.FromArgb(10, 106, 211, 255), LinearGradientMode.Vertical))
                {
                    g.FillPath(bg, path);
                }
                using (Pen p = new Pen(Color.FromArgb(updateHover ? 180 : 96, 106, 211, 255), 1f)) g.DrawPath(p, path);
                if (updateProgress > 0)
                {
                    int pct = Math.Min(100, updateProgress);
                    Region oldClip = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(210, 106, 211, 255)))
                    {
                        int barW = (int)Math.Round((rect.Width - 2) * pct / 100f);
                        g.FillRectangle(pb, rect.X + 1, rect.Bottom - 4, barW, 3);
                    }
                    g.Clip = oldClip;
                }
            }
            RectangleF gb = new RectangleF(rect.X + 12, rect.Y + 9, 24, 24);
            using (GraphicsPath gp = IconFactory.RoundedRect(gb, 7f))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(28, 106, 211, 255))) g.FillPath(b, gp);
                using (Pen p = new Pen(Color.FromArgb(120, 106, 211, 255), 1f)) g.DrawPath(p, gp);
            }
            PixelIcons.Draw(g, updateBusy ? "🔄" : "↑", new RectangleF(gb.X + 5, gb.Y + 5, 14, 14), Theme.Accent);
            g.SmoothingMode = old;
            string txt = FitText(g, updateText, fBanner, rect.Width - 86);
            DrawPlain(g, txt, fBanner, Color.FromArgb(240, 248, 255), rect.X + 46, rect.Y + 15);
            if (!updateBusy) DrawPlain(g, "→", fBanner, Theme.Accent, rect.Right - 30, rect.Y + 15);
        }

        private void DrawCodeCard(Graphics g, int dy)
        {
            Rectangle rect = new Rectangle(MarginX, Card1Top + dy, CardW, Card1H);
            DrawCard(g, rect, 18f, 18, Theme.Card);
            float x = rect.X + 20f;
            float y = rect.Y;
            DrawTracked(g, "КОД ПОДКЛЮЧЕНИЯ", fCaption, Theme.Muted, x, y + 15, 1.6f);
            DrawLedCode(g, config.Token, x, y + 42, 7f);

            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(34, 168, 240, 106)))
            {
                g.FillEllipse(glow, x - 3, y + 119 - 3, 12, 12);
            }
            using (SolidBrush db = new SolidBrush(Theme.Lime))
            {
                g.FillRectangle(db, x, y + 119, 6, 6);
            }
            g.SmoothingMode = old;
            DrawTracked(g, "СЕРВЕР ЗАПУЩЕН", fStatus, Theme.Lime, x + 13, y + 116, 1.2f);
            DrawTrackedRight(g, "ПОДКЛЮЧЕНО УСТРОЙСТВ: " + authCount, fDevices, authCount > 0 ? Theme.Lime : Theme.Muted, rect.Right - 20, y + 117, 1.0f);
        }

        private void DrawInfoCard(Graphics g, int dy)
        {
            Rectangle rect = new Rectangle(MarginX, Card2Top + dy, CardW, Card2H);
            DrawCard(g, rect, 18f, 14, Theme.Card);
            float x = rect.X + 20f;
            float y = rect.Y;

            DrawTracked(g, "IP КОМПЬЮТЕРА", fCaption, Theme.Muted, x, y + 15, 1.6f);
            DrawPlain(g, FitText(g, ipText, fIp, 232), fIp, Theme.Text, x, y + 29);

            DrawTracked(g, "ВЕБ-ПУЛЬТ", fCaption, Theme.Muted, x, y + 58, 1.6f);
            DrawPlain(g, FitText(g, webText, fWeb, 232), fWeb, webColor, x, y + 72);

            string[] hints = new string[]
            {
                "Телефон и ПК — в одной сети Wi-Fi.",
                "iPhone: наведите камеру на QR-код.",
                "Android: PCDeck.apk → «Найти ПК».",
                "Брандмауэр: разрешите доступ."
            };
            for (int i = 0; i < hints.Length; i++)
            {
                float hy = y + 102 + i * 17;
                DrawTracked(g, "0" + (i + 1), fHintNum, Theme.Accent, x, hy, 1.0f);
                DrawPlain(g, FitText(g, hints[i], fHint, 226), fHint, Theme.Text2, x + 18, hy);
            }

            if (qrBitmap != null)
            {
                RectangleF qr = new RectangleF(rect.X + 280, y + 18, QrSize, QrSize);
                SmoothingMode old = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = IconFactory.RoundedRect(qr, 13f))
                {
                    using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, path);
                    Region oldClip = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    int qx = (int)Math.Round(qr.X + (QrSize - qrBitmap.Width) / 2f);
                    int qy = (int)Math.Round(qr.Y + (QrSize - qrBitmap.Height) / 2f);
                    InterpolationMode oldInterp = g.InterpolationMode;
                    PixelOffsetMode oldPixel = g.PixelOffsetMode;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(qrBitmap, qx, qy, qrBitmap.Width, qrBitmap.Height);
                    g.InterpolationMode = oldInterp;
                    g.PixelOffsetMode = oldPixel;
                    g.Clip = oldClip;
                }
                g.SmoothingMode = old;
            }
        }

        private void DrawProgCard(Graphics g, int dy)
        {
            DrawTracked(g, "ПРОГРАММЫ НА ТЕЛЕФОНЕ", fCaption, Theme.Muted, MarginX + 2, ProgCaptionTop + dy, 1.6f);
            Rectangle rect = new Rectangle(MarginX, ProgTop + dy, CardW, ProgH);
            DrawCard(g, rect, 18f, 10, Theme.Card);
            if (programsCount == 0)
            {
                DrawPlain(g, "Пока пусто — нажмите «Добавить программу…»", fEmpty, Theme.Text2, rect.X + 16, rect.Y + 38);
            }
        }

        private void DrawLogCard(Graphics g, int dy)
        {
            DrawTracked(g, "ЖУРНАЛ", fCaption, Theme.Muted, MarginX + 2, LogCaptionTop + dy, 1.6f);
            Rectangle rect = new Rectangle(MarginX, LogTop + dy, CardW, LogH);
            DrawCard(g, rect, 14f, 0, Theme.LogBg);
        }

        // ---------- program list ----------

        private void DrawProgramItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= listPrograms.Items.Count) return;
            ProgramItem item = listPrograms.Items[e.Index] as ProgramItem;
            if (item == null) return;
            Graphics g = e.Graphics;
            Rectangle r = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush bg = new SolidBrush(Theme.Card)) g.FillRectangle(bg, r);
            if (selected)
            {
                SmoothingMode oldSm = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF sr = new RectangleF(r.X + 1, r.Y + 2, r.Width - 3, r.Height - 4);
                using (GraphicsPath path = IconFactory.RoundedRect(sr, 11f))
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(24, 106, 211, 255))) g.FillPath(b, path);
                    using (Pen p = new Pen(Color.FromArgb(72, 106, 211, 255), 1f)) g.DrawPath(p, path);
                }
                using (SolidBrush bar = new SolidBrush(Theme.Accent))
                {
                    using (GraphicsPath barPath = IconFactory.RoundedRect(new RectangleF(r.X + 4, r.Y + 11, 3, r.Height - 22), 1.5f))
                    {
                        g.FillPath(bar, barPath);
                    }
                }
                g.SmoothingMode = oldSm;
            }
            Color iconColor = selected ? Theme.Accent : Theme.Text;
            RectangleF ibox = new RectangleF(r.X + 14, r.Y + (r.Height - 22) / 2f, 22, 22);
            if (!PixelIcons.Draw(g, item.Icon, ibox, iconColor))
            {
                TextRenderer.DrawText(g, item.Icon, fEmoji, new Rectangle(r.X + 10, r.Y + 2, 34, r.Height - 4), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            }
            string name = string.IsNullOrEmpty(item.Name) ? "(без имени)" : item.Name;
            TextRenderer.DrawText(g, name, fName, new Rectangle(r.X + 46, r.Y + 3, r.Width - 56, 17), Theme.Text,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, item.Path, fPath, new Rectangle(r.X + 46, r.Y + 20, r.Width - 56, 16), Theme.Muted,
                TextFormatFlags.EndEllipsis | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        private void RefreshPrograms()
        {
            if (listPrograms == null) return;
            int sel = listPrograms.SelectedIndex;
            List<ProgramItem> items = config.SnapshotPrograms();
            listPrograms.BeginUpdate();
            listPrograms.Items.Clear();
            foreach (ProgramItem it in items) listPrograms.Items.Add(it);
            listPrograms.EndUpdate();
            programsCount = listPrograms.Items.Count;
            if (sel >= 0 && sel < programsCount) listPrograms.SelectedIndex = sel;
            UpdateProgramButtons();
            listPrograms.Invalidate();
            Invalidate();
        }

        private void UpdateProgramButtons()
        {
            if (btnRemoveProgram != null) btnRemoveProgram.Enabled = listPrograms != null && listPrograms.SelectedIndex >= 0;
        }

        private void AddProgramsFromDialog()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Выберите программу для кнопки на телефоне";
                dlg.Filter = "Программы (*.exe)|*.exe|Ярлыки (*.lnk)|*.lnk|Все файлы (*.*)|*.*";
                dlg.Multiselect = true;
                dlg.CheckFileExists = true;
                try { dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                int added = 0;
                int skipped = 0;
                List<string> addedNames = new List<string>();
                foreach (string file in dlg.FileNames)
                {
                    string real = ProgramsHelper.ResolveShortcut(file);
                    ProgramItem item = ProgramsHelper.CreateItem(real);
                    if (item == null) { skipped++; continue; }
                    if (config.HasProgramPath(item.Path)) { skipped++; continue; }
                    if (!config.AddProgram(item)) { skipped++; continue; }
                    added++;
                    addedNames.Add(item.Name);
                }
                if (added > 0)
                {
                    RefreshPrograms();
                    AppendLog("На телефон добавлено кнопок: " + added + " (" + string.Join(", ", addedNames.ToArray()) + ")");
                    RaiseProgramsChanged();
                }
                if (skipped > 0)
                {
                    AppendLog("Программы пропущены: " + skipped + " (уже в списке или файл недоступен)");
                }
            }
        }

        private void RemoveSelectedProgram()
        {
            if (listPrograms == null || listPrograms.SelectedIndex < 0) return;
            ProgramItem item = listPrograms.Items[listPrograms.SelectedIndex] as ProgramItem;
            if (item == null) return;
            if (!config.RemoveProgram(item.Id)) return;
            int next = listPrograms.SelectedIndex;
            RefreshPrograms();
            if (listPrograms.Items.Count > 0)
            {
                if (next >= listPrograms.Items.Count) next = listPrograms.Items.Count - 1;
                listPrograms.SelectedIndex = next;
            }
            AppendLog("Кнопка убрана с телефона: " + item.Name);
            RaiseProgramsChanged();
        }

        private void RaiseProgramsChanged()
        {
            Action handler = ProgramsChanged;
            if (handler != null) handler();
        }

        public void ShowUpdateBanner(string version, string url, bool selfUpdate)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, string, bool>(ShowUpdateBanner), version, url, selfUpdate); } catch { }
                return;
            }
            updateUrl = url ?? "";
            updateSelfUpdate = selfUpdate;
            updateBusy = false;
            updateProgress = -1;
            updateText = selfUpdate
                ? "Обновить до " + version + " — скачать и установить"
                : "Вышла новая версия " + version + " — скачать с GitHub";
            if (!updateVisible)
            {
                updateVisible = true;
                contentShift = UpdateShift;
                ClientSize = new Size(ClientSize.Width, ClientSize.Height + UpdateShift);
                LayoutControls();
            }
            Invalidate();
        }

        public void SetUpdateBusy(bool busy, string text, int percent)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<bool, string, int>(SetUpdateBusy), busy, text, percent); } catch { }
                return;
            }
            updateBusy = busy;
            if (text != null) updateText = text;
            updateProgress = percent;
            if (busy && updateHover)
            {
                updateHover = false;
                Cursor = Cursors.Default;
            }
            Invalidate(UpdateBannerRect);
        }

        public void SetUpdateProgress(string text, int percent)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, int>(SetUpdateProgress), text, percent); } catch { }
                return;
            }
            if (text != null) updateText = text;
            updateProgress = percent;
            Invalidate(UpdateBannerRect);
        }

        public void SetUpdateFailed(string text)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(SetUpdateFailed), text); } catch { }
                return;
            }
            updateBusy = false;
            updateSelfUpdate = false;
            updateProgress = -1;
            if (text != null) updateText = text;
            Invalidate(UpdateBannerRect);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hov = updateVisible && !updateBusy && UpdateBannerRect.Contains(e.Location);
            if (hov != updateHover)
            {
                updateHover = hov;
                Cursor = hov ? Cursors.Hand : Cursors.Default;
                Invalidate(UpdateBannerRect);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (updateHover)
            {
                updateHover = false;
                Cursor = Cursors.Default;
                if (updateVisible) Invalidate(UpdateBannerRect);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (!updateVisible || updateBusy || !UpdateBannerRect.Contains(e.Location)) return;
            if (updateSelfUpdate)
            {
                Action handler = UpdateRequested;
                if (handler != null) handler();
            }
            else
            {
                OpenUpdateUrl();
            }
        }

        private void OpenUpdateUrl()
        {
            string url = updateUrl;
            if (string.IsNullOrEmpty(url)) return;
            try { Process.Start(url); }
            catch
            {
                MessageBox.Show("Не удалось открыть браузер. Ссылка на страницу релиза:\n" + url,
                    "PC Deck Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void CopyTokenFromUi()
        {
            try
            {
                Clipboard.SetText(config.Token);
                FlashCopied();
            }
            catch
            {
                MessageBox.Show("Не удалось скопировать код в буфер обмена.", "PC Deck Server",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void UpdateWebAddress(int port)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<int>(UpdateWebAddress), port); } catch { }
                return;
            }
            if (port > 0)
            {
                List<string> ips = NetInfo.GetLocalIPv4();
                string host = ips.Count > 0 ? ips[0] : "localhost";
                webText = "http://" + host + ":" + port + "/";
                webColor = Theme.Accent;
                ShowQr("http://" + host + ":" + port + "/#" + config.Token);
            }
            else
            {
                webText = "Веб-пульт выключен";
                webColor = Theme.Muted;
                ShowQr(null);
            }
            Invalidate();
        }

        private void ShowQr(string url)
        {
            Bitmap old = qrBitmap;
            qrBitmap = null;
            if (!string.IsNullOrEmpty(url))
            {
                qrBitmap = QrCode.Render(url, QrSize);
            }
            if (old != null) old.Dispose();
        }

        public void FlashCopied()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(FlashCopied)); } catch { }
                return;
            }
            btnCopy.Text = "СКОПИРОВАНО";
            copyTimer.Stop();
            copyTimer.Start();
        }

        public void UpdateAuthCount(int count)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<int>(UpdateAuthCount), count); } catch { }
                return;
            }
            authCount = count;
            Invalidate(new Rectangle(MarginX, Card1Top + contentShift, CardW, Card1H));
        }

        public void AppendLog(string text)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(AppendLog), text); } catch { }
                return;
            }
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + text;
            recentLogs.Add(line);
            if (recentLogs.Count > 200) recentLogs.RemoveAt(0);
            if (txtLog == null) return;
            if (txtLog.TextLength > 16000)
            {
                txtLog.Text = txtLog.Text.Substring(txtLog.TextLength - 10000);
            }
            txtLog.AppendText(line + Environment.NewLine);
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.ScrollToCaret();
        }
    }
}
