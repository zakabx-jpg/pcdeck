using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

namespace PcDeck
{
    internal static class Theme
    {
        public static Color Bg = Color.FromArgb(5, 7, 10);
        public static Color Card = Color.FromArgb(13, 17, 22);
        public static Color CardHi = Color.FromArgb(17, 22, 29);
        public static Color Field = Color.FromArgb(11, 15, 20);
        public static Color LogBg = Color.FromArgb(6, 9, 13);
        public static Color Text = Color.FromArgb(243, 246, 248);
        public static Color Text2 = Color.FromArgb(152, 163, 175);
        public static Color Muted = Color.FromArgb(95, 107, 119);
        public static Color Accent = Color.FromArgb(106, 211, 255);
        public static Color Accent2 = Color.FromArgb(46, 159, 230);
        public static Color AccentLight = Color.FromArgb(143, 226, 255);
        public static Color AccentMid = Color.FromArgb(86, 195, 246);
        public static Color OnAccent = Color.FromArgb(4, 18, 28);
        public static Color Lime = Color.FromArgb(168, 240, 106);
        public static Color Amber = Color.FromArgb(255, 194, 102);
        public static Color Danger = Color.FromArgb(255, 107, 107);
        public static Color LogText = Color.FromArgb(170, 182, 194);
        public static Color Line = Color.FromArgb(19, 255, 255, 255);
        public static Color Line2 = Color.FromArgb(36, 255, 255, 255);
        public static Color Glow = Color.FromArgb(64, 160, 255);
        public static Color Bright = Color.FromArgb(246, 250, 255);

        public static ThemeShape Shape = ThemeShape.Round;
        public static BackdropKind Backdrop = BackdropKind.Dots;
        public static string FontFamilyName = "Consolas";
        public static float FontScale = 1f;

        public static Color Alpha(Color c, int alpha)
        {
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }

        public static Color Mix(Color a, Color b, float k)
        {
            if (k <= 0f) return a;
            if (k >= 1f) return b;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * k),
                (int)Math.Round(a.R + (b.R - a.R) * k),
                (int)Math.Round(a.G + (b.G - a.G) * k),
                (int)Math.Round(a.B + (b.B - a.B) * k));
        }

        public static void Use(ThemePalette p)
        {
            if (p == null) return;
            Bg = p.Bg;
            Card = p.Card;
            CardHi = p.CardHi;
            Field = p.Field;
            LogBg = p.LogBg;
            Text = p.Text;
            Text2 = p.Text2;
            Muted = p.Muted;
            Accent = p.Accent;
            Accent2 = p.Accent2;
            AccentLight = p.AccentLight;
            AccentMid = p.AccentMid;
            OnAccent = p.OnAccent;
            Lime = p.Lime;
            Amber = p.Amber;
            Danger = p.Danger;
            LogText = p.LogText;
            Line = p.Line;
            Line2 = p.Line2;
            Glow = p.Glow;
            Bright = p.Bright;
            Shape = ParseShape(p.Shape);
            Backdrop = ParseBackdrop(p.Backdrop);
            FontFamilyName = string.IsNullOrEmpty(p.Font) ? "Consolas" : p.Font;
            FontScale = p.FontScale > 0.1f ? p.FontScale : 1f;
        }

        private static ThemeShape ParseShape(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "chamfer": return ThemeShape.Chamfer;
                case "pill": return ThemeShape.Pill;
                case "tube": return ThemeShape.Tube;
                case "oct": return ThemeShape.Oct;
                default: return ThemeShape.Round;
            }
        }

        private static BackdropKind ParseBackdrop(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "scan": return BackdropKind.Scan;
                case "crt": return BackdropKind.Crt;
                case "grid": return BackdropKind.Grid;
                case "embers": return BackdropKind.Embers;
                default: return BackdropKind.Dots;
            }
        }

        public static Font Mono(float size, FontStyle style)
        {
            float px = size * FontScale;
            try
            {
                return new Font(FontFamilyName, px, style);
            }
            catch
            {
                return new Font(FontFamilyName, px, FontStyle.Regular);
            }
        }
    }

    internal enum ThemeShape
    {
        Round,
        Chamfer,
        Pill,
        Tube,
        Oct
    }

    internal enum BackdropKind
    {
        Dots,
        Scan,
        Crt,
        Grid,
        Embers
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

        public static GraphicsPath ChamferRect(RectangleF r, float cut, bool tl, bool tr, bool br, bool bl)
        {
            if (cut * 2f > r.Width) cut = r.Width / 2f;
            if (cut * 2f > r.Height) cut = r.Height / 2f;
            List<PointF> pts = new List<PointF>();
            if (tl) pts.Add(new PointF(r.Left + cut, r.Top)); else pts.Add(new PointF(r.Left, r.Top));
            if (tr) { pts.Add(new PointF(r.Right - cut, r.Top)); pts.Add(new PointF(r.Right, r.Top + cut)); }
            else pts.Add(new PointF(r.Right, r.Top));
            if (br) { pts.Add(new PointF(r.Right, r.Bottom - cut)); pts.Add(new PointF(r.Right - cut, r.Bottom)); }
            else pts.Add(new PointF(r.Right, r.Bottom));
            if (bl) { pts.Add(new PointF(r.Left + cut, r.Bottom)); pts.Add(new PointF(r.Left, r.Bottom - cut)); }
            else pts.Add(new PointF(r.Left, r.Bottom));
            if (tl) pts.Add(new PointF(r.Left, r.Top + cut));
            GraphicsPath path = new GraphicsPath();
            path.AddPolygon(pts.ToArray());
            path.CloseFigure();
            return path;
        }

        public static float CutOf(RectangleF r, float radius)
        {
            if (r.Height <= 48f) return Math.Min(r.Width * 0.4f, Math.Max(5f, r.Height * 0.30f));
            float c = radius * 0.92f;
            float max = Math.Min(r.Width, r.Height) * 0.28f;
            if (c > max) c = max;
            return Math.Max(4f, c);
        }

        public static GraphicsPath ShapePath(RectangleF r, float radius)
        {
            switch (Theme.Shape)
            {
                case ThemeShape.Chamfer:
                    return ChamferRect(r, CutOf(r, radius), true, false, true, false);
                case ThemeShape.Pill:
                    return RoundedRect(r, r.Height <= 48f ? r.Height / 2f : radius * 1.5f);
                case ThemeShape.Tube:
                    return RoundedRect(r, r.Height <= 48f ? r.Height / 2f : radius + 2f);
                case ThemeShape.Oct:
                    return ChamferRect(r, CutOf(r, radius), true, true, true, true);
                default:
                    return RoundedRect(r, radius);
            }
        }

        public static GraphicsPath IconPath(RectangleF r, float size)
        {
            switch (Theme.Shape)
            {
                case ThemeShape.Chamfer:
                    return ChamferRect(r, size * 0.26f, true, false, true, false);
                case ThemeShape.Pill:
                    return RoundedRect(r, size * 0.34f);
                case ThemeShape.Tube:
                    return RoundedRect(r, size * 0.30f);
                case ThemeShape.Oct:
                    return ChamferRect(r, size * 0.27f, true, true, true, true);
                default:
                    return RoundedRect(r, size * 0.24f);
            }
        }

        public static void Decorate(Graphics g, RectangleF r, float radius, Color accent, Color inner)
        {
            if (r.Height < 24f) return;
            if (Theme.Shape == ThemeShape.Chamfer)
            {
                float cut = CutOf(r, radius);
                using (Pen p = new Pen(Theme.Alpha(accent, 200), 2f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, r.Left + 1.5f, r.Top + cut - 1f, r.Left + cut - 1f, r.Top + 1.5f);
                    g.DrawLine(p, r.Right - cut + 1f, r.Bottom - 1.5f, r.Right - 1.5f, r.Bottom - cut + 1f);
                }
            }
            else if (Theme.Shape == ThemeShape.Tube || Theme.Shape == ThemeShape.Oct)
            {
                float inset = 3f;
                RectangleF innerRect = new RectangleF(r.X + inset, r.Y + inset, r.Width - inset * 2f, r.Height - inset * 2f);
                if (innerRect.Width > 6f && innerRect.Height > 6f)
                {
                    using (GraphicsPath ip = ShapePath(innerRect, radius))
                    using (Pen p = new Pen(inner, 1f)) g.DrawPath(p, ip);
                }
            }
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
                    using (GraphicsPath path = IconPath(rect, size))
                    using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, size, size),
                        Theme.AccentLight, Theme.Accent2, 45f))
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

        public void RefreshTheme()
        {
            BackColor = Theme.Card;
            Font = Theme.Mono(8.5f, FontStyle.Bold);
            Invalidate();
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
                fill = hover ? Theme.Alpha(Theme.Accent, 36) : Theme.Alpha(Theme.Accent, 22);
                border = Theme.Alpha(Theme.Accent, hover ? 160 : 96);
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
            using (GraphicsPath path = IconFactory.ShapePath(r, 11f))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = new Pen(border, 1f)) g.DrawPath(p, path);
            }
            if (Enabled)
            {
                Color deco = Kind == MonoButtonKind.Danger ? Theme.Danger : Theme.Accent;
                Color frame = Kind == MonoButtonKind.Accent ? Theme.Alpha(Theme.Accent, 110)
                    : Kind == MonoButtonKind.Danger ? Theme.Alpha(Theme.Danger, 90) : Theme.Alpha(Theme.Accent, 70);
                IconFactory.Decorate(g, r, 11f, deco, frame);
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
        private Icon icon;
        private readonly List<Icon> retiredIcons = new List<Icon>();
        private SettingsDialog settingsDialog;
        private NotifyIcon tray;
        private bool exiting;
        private bool balloonShown;
        private Timer updateTimer;
        private bool updateChecking;
        private bool updateFound;
        private string balloonUrl;
        private bool balloonSelfUpdate;
        private bool balloonApkUpdate;
        private UpdateInfo pendingUpdate;
        private UpdateAsset pendingApkAsset;
        private string pendingApkVersion = "";
        private string pendingApkUrl = "";
        private bool apkDownloading;
        private FileSystemWatcher apkWatcher;
        private Timer apkWatchTimer;
        private bool updating;
        private bool updatePromptOpen;
        private bool whatsNewShown;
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
            server.ProgramsEdited += delegate { RefreshProgramsFromClient(); };
            web.ProgramsEdited += delegate { RefreshProgramsFromClient(); };
            web.ProgramsBroadcaster = delegate
            {
                try { System.Threading.ThreadPool.QueueUserWorkItem(delegate { server.BroadcastPrograms(); }); } catch { }
            };
            form.ProgramsChanged += delegate
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { server.BroadcastPrograms(); });
            };
            form.FormClosing += OnFormClosing;
            form.UpdateRequested += delegate { BeginSelfUpdate(); };
            form.ApkUpdateRequested += delegate { BeginApkDownload(); };
            form.SettingsRequested += delegate { OpenSettings(); };
            server.ThemeSetter = ApplyThemeRequest;
            web.ThemeSetter = ApplyThemeRequest;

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
            ToolStripMenuItem settingsItem = new ToolStripMenuItem("Настройки…");
            settingsItem.ToolTipText = "Запуск с Windows и тема оформления PC Deck";
            settingsItem.Click += delegate { OpenSettings(); };
            menu.Items.Add(settingsItem);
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

            form.Shown += delegate { ShowWhatsNewOnStartup(); ShowApkNoticeOnStartup(); };
            form.Show();
            form.Activate();
            StartUpdateChecks();
            StartApkWatcher();
        }

        private void ShowApkNoticeOnStartup()
        {
            if (exiting || form.IsDisposed) return;
            bool configChanged;
            ApkChange change = ApkUpdateTracker.ProcessStartup(config, out configChanged);
            if (configChanged)
            {
                try { config.Save(); } catch { }
            }
            if (change != null) NotifyApkChange(change);
        }

        private void NotifyApkChange(ApkChange change)
        {
            if (change == null || exiting || form.IsDisposed) return;
            string version = (change.Version ?? "").Trim();
            string who = SelfUpdater.ApkFileName + (version.Length > 0 ? " (версия " + version + ")" : "");
            string logText;
            string balloonText;
            if (change.FromUpdate)
            {
                logText = "APK обновлён: " + who + " сохранён рядом с программой — установите на Android-телефон";
                balloonText = who + " сохранён рядом с программой. Установите его на Android-телефон.";
            }
            else
            {
                logText = "APK обновлён: " + SelfUpdater.ApkFileName + " рядом с программой изменён — установите на Android-телефон";
                balloonText = "Файл " + SelfUpdater.ApkFileName + " рядом с программой обновлён. Установите его на Android-телефон.";
            }
            form.AppendLog(logText);
            ShowBalloon(null, false, "APK обновлён", balloonText, ToolTipIcon.Info);
        }

        private void StartApkWatcher()
        {
            if (exiting) return;
            try
            {
                string exe = SelfUpdater.ExecutablePath();
                string dir = string.IsNullOrEmpty(exe) ? "" : Path.GetDirectoryName(exe);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
                apkWatchTimer = new Timer();
                apkWatchTimer.Interval = 1200;
                apkWatchTimer.Tick += OnApkWatchTimerTick;
                apkWatcher = new FileSystemWatcher(dir, SelfUpdater.ApkFileName);
                apkWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime;
                apkWatcher.Changed += OnApkFileEvent;
                apkWatcher.Created += OnApkFileEvent;
                apkWatcher.Renamed += OnApkFileRenamed;
                apkWatcher.EnableRaisingEvents = true;
            }
            catch
            {
                StopApkWatcher();
            }
        }

        private void StopApkWatcher()
        {
            if (apkWatcher != null)
            {
                try
                {
                    apkWatcher.EnableRaisingEvents = false;
                    apkWatcher.Dispose();
                }
                catch
                {
                }
                apkWatcher = null;
            }
            if (apkWatchTimer != null)
            {
                try { apkWatchTimer.Stop(); } catch { }
            }
        }

        private void OnApkFileEvent(object sender, FileSystemEventArgs e)
        {
            ScheduleLocalApkCheckFromAnyThread();
        }

        private void OnApkFileRenamed(object sender, RenamedEventArgs e)
        {
            ScheduleLocalApkCheckFromAnyThread();
        }

        private void ScheduleLocalApkCheckFromAnyThread()
        {
            if (exiting || form == null || form.IsDisposed) return;
            try
            {
                if (!form.IsHandleCreated) return;
                form.BeginInvoke(new Action(ScheduleLocalApkCheck));
            }
            catch
            {
            }
        }

        private void ScheduleLocalApkCheck()
        {
            if (exiting || form == null || form.IsDisposed || apkWatchTimer == null) return;
            apkWatchTimer.Stop();
            apkWatchTimer.Start();
        }

        private void OnApkWatchTimerTick(object sender, EventArgs e)
        {
            if (apkWatchTimer != null) apkWatchTimer.Stop();
            CheckLocalApkOnUi();
        }

        private void CheckLocalApkOnUi()
        {
            if (exiting || form == null || form.IsDisposed || updating || apkDownloading) return;
            bool configChanged;
            ApkChange change = ApkUpdateTracker.CheckLocal(config, out configChanged);
            if (configChanged)
            {
                try { config.Save(); } catch { }
            }
            if (change != null) NotifyApkChange(change);
        }

        private void ShowWhatsNewOnStartup()
        {
            if (exiting) return;
            string current = UpdateChecker.NormalizeTag(UpdateChecker.CurrentVersion);
            string prev = UpdateChecker.NormalizeTag(config.LastVersion ?? "");
            bool isUpdate = prev.Length > 0 ? !string.Equals(prev, current, StringComparison.OrdinalIgnoreCase) : config.ExistedBefore;

            PendingNotes pending = WhatsNewStore.ReadPending();
            if (pending != null) WhatsNewStore.ClearPending();

            config.LastVersion = UpdateChecker.CurrentVersion;
            try { config.Save(); } catch { }

            if (pending != null && !string.IsNullOrEmpty(pending.Body) &&
                string.Equals(UpdateChecker.NormalizeTag(pending.Version), current, StringComparison.OrdinalIgnoreCase))
            {
                ShowWhatsNew(pending.Version, pending.Body);
                return;
            }
            if (!isUpdate) return;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateInfo cur = null;
                try { cur = UpdateChecker.CheckCurrent(); } catch { }
                if (cur == null || !cur.Ok || string.IsNullOrEmpty(cur.Body)) return;
                if (exiting || form.IsDisposed) return;
                try
                {
                    form.BeginInvoke(new Action<string, string>(ShowWhatsNewIfRunning), cur.Version, cur.Body);
                }
                catch { }
            });
        }

        private void ShowWhatsNewIfRunning(string version, string body)
        {
            if (exiting || form.IsDisposed) return;
            ShowWhatsNew(version, body);
        }

        private void ShowWhatsNew(string version, string body)
        {
            if (exiting || whatsNewShown) return;
            whatsNewShown = true;
            try
            {
                using (WhatsNewDialog dlg = new WhatsNewDialog(version, body))
                {
                    dlg.Icon = icon;
                    if (form.Visible)
                    {
                        if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
                        dlg.ShowDialog(form);
                    }
                    else
                    {
                        dlg.StartPosition = FormStartPosition.CenterScreen;
                        dlg.ShowDialog();
                    }
                }
            }
            catch
            {
            }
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
            StopApkWatcher();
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

        private bool ApplyThemeRequest(string id, string source)
        {
            if (exiting || form.IsDisposed || !form.IsHandleCreated) return false;
            try
            {
                if (form.InvokeRequired)
                {
                    return (bool)form.Invoke(new Func<string, string, bool>(ApplyThemeRequest), id, source);
                }
                return SelectThemeCore(id, source);
            }
            catch
            {
                return false;
            }
        }

        private bool SelectThemeCore(string id, string source)
        {
            if (exiting) return false;
            ThemePalette palette = Themes.Normalize(id);
            if (palette.Id == Themes.CurrentId) return true;
            Themes.Apply(palette.Id);
            config.Theme = palette.Id;
            try { config.Save(); } catch { }
            try
            {
                Icon old = icon;
                icon = IconFactory.CreateAppIcon(32);
                if (old != null) retiredIcons.Add(old);
                form.Icon = icon;
                if (tray != null) tray.Icon = icon;
            }
            catch
            {
            }
            form.RefreshThemeUi();
            if (settingsDialog != null) settingsDialog.SyncTheme(palette.Id);
            form.AppendLog(source == null ? "Тема изменена: " + palette.Name : "Тема изменена: " + palette.Name + " — " + source);
            System.Threading.ThreadPool.QueueUserWorkItem(delegate { server.BroadcastTheme(); });
            return true;
        }

        private void OpenSettings()
        {
            if (exiting || form == null || form.IsDisposed) return;
            try
            {
                using (SettingsDialog dlg = new SettingsDialog(
                    Themes.CurrentId,
                    AutoStart.IsEnabled,
                    delegate(bool enable) { return AutoStart.SetEnabled(enable); },
                    delegate(string id) { return ApplyThemeRequest(id, "Настройки"); },
                    delegate(string text) { form.AppendLog(text); }))
                {
                    dlg.Icon = icon;
                    settingsDialog = dlg;
                    if (form.Visible)
                    {
                        if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
                        dlg.ShowDialog(form);
                    }
                    else
                    {
                        dlg.StartPosition = FormStartPosition.CenterScreen;
                        dlg.ShowDialog();
                    }
                }
            }
            catch
            {
            }
            finally
            {
                settingsDialog = null;
            }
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
            if (apkDownloading) return;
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
            if (exiting || form.IsDisposed || updating || apkDownloading) return;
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
            CheckLocalApkOnUi();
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
                return;
            }
            bool apkAnnounced = HandleReleaseApk(info, manual);
            if (!apkAnnounced && manual)
            {
                form.AppendLog("Обновлений нет: установлена последняя версия " + UpdateChecker.CurrentVersion);
                ShowBalloon(null, false, "Обновлений нет",
                    "Установлена последняя версия PC Deck " + UpdateChecker.CurrentVersion + ".", ToolTipIcon.Info);
            }
        }

        private bool HandleReleaseApk(UpdateInfo info, bool manual)
        {
            if (info == null || info.ApkAsset == null || !info.ApkAsset.Usable) return false;
            if (UpdateChecker.CompareVersions(info.Version, UpdateChecker.CurrentVersion) != 0) return false;
            string remote = ApkUpdateTracker.NormalizeDigest(info.ApkAsset.Sha256);
            if (remote.Length == 0) return false;
            string local = ApkUpdateTracker.NormalizeDigest(config.ApkDigest);
            string seen = ApkUpdateTracker.NormalizeDigest(config.ApkSeenDigest);
            bool sameLocal = local.Length > 0 && string.Equals(remote, local, StringComparison.OrdinalIgnoreCase);
            bool alreadySeen = string.Equals(remote, seen, StringComparison.OrdinalIgnoreCase);
            if (sameLocal)
            {
                if (!alreadySeen)
                {
                    config.ApkSeenDigest = remote;
                    try { config.Save(); } catch { }
                }
                return false;
            }
            string ver = info.Version ?? "";
            string url = info.Url ?? "";
            if (!alreadySeen)
            {
                config.ApkSeenDigest = remote;
                try { config.Save(); } catch { }
                pendingApkAsset = info.ApkAsset;
                pendingApkVersion = ver;
                pendingApkUrl = url;
                form.ShowApkUpdateBanner(ver, url);
                string title = ver.Length > 0 ? "Вышел новый APK " + ver : "Вышел новый APK";
                form.AppendLog(title + " — нажмите «Скачать» в окне программы или в трее");
                ShowApkBalloon(title, "Нажмите, чтобы скачать " + SelfUpdater.ApkFileName + " рядом с программой.");
                return true;
            }
            if (manual)
            {
                pendingApkAsset = info.ApkAsset;
                pendingApkVersion = ver;
                pendingApkUrl = url;
                form.ShowApkUpdateBanner(ver, url);
                return true;
            }
            return false;
        }

        private void ShowBalloon(string url, bool selfUpdate, string title, string text, ToolTipIcon icon)
        {
            balloonUrl = url;
            balloonSelfUpdate = selfUpdate && url != null;
            balloonApkUpdate = false;
            if (tray == null) return;
            try { tray.ShowBalloonTip(url != null ? 8000 : 4000, title, text, icon); } catch { }
        }

        private void ShowApkBalloon(string title, string text)
        {
            balloonUrl = "";
            balloonSelfUpdate = false;
            balloonApkUpdate = true;
            if (tray == null) return;
            try { tray.ShowBalloonTip(8000, title, text, ToolTipIcon.Info); } catch { }
        }

        private void OnBalloonClick()
        {
            if (balloonApkUpdate)
            {
                balloonApkUpdate = false;
                BeginApkDownload();
            }
            else if (balloonSelfUpdate)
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
            if (exiting || updating || updatePromptOpen || apkDownloading) return;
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
                if (!includeApk)
                {
                    string declinedDigest = ApkUpdateTracker.NormalizeDigest(info.ApkAsset.Sha256);
                    if (declinedDigest.Length > 0)
                    {
                        config.ApkSeenDigest = declinedDigest;
                        try { config.Save(); } catch { }
                    }
                }
            }
            updating = true;
            balloonSelfUpdate = false;
            balloonApkUpdate = false;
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

        private void OnApkDownloaded()
        {
            if (exiting) return;
            apkDownloading = false;
            string digest = pendingApkAsset != null ? ApkUpdateTracker.NormalizeDigest(pendingApkAsset.Sha256) : "";
            if (digest.Length > 0)
            {
                config.ApkDigest = digest;
                config.ApkSeenDigest = digest;
                try { config.Save(); } catch { }
            }
            string ver = pendingApkVersion ?? "";
            pendingApkAsset = null;
            pendingApkVersion = "";
            pendingApkUrl = "";
            form.HideUpdateBanner();
            ApkChange change = new ApkChange();
            change.Digest = digest;
            change.Version = ver;
            change.FromUpdate = true;
            NotifyApkChange(change);
        }

        private void OnApkDownloadFailed(string error)
        {
            if (exiting) return;
            apkDownloading = false;
            balloonApkUpdate = false;
            form.SetUpdateFailed("Ошибка загрузки APK — скачать с GitHub");
            form.AppendLog("Не удалось скачать " + SelfUpdater.ApkFileName + ": " + error);
            string url = !string.IsNullOrEmpty(pendingApkUrl) ? pendingApkUrl : UpdateChecker.ReleasesPageUrl;
            ShowBalloon(url, false, "Не удалось скачать APK",
                "Скачайте новый APK вручную со страницы релиза на GitHub.", ToolTipIcon.Warning);
        }

        private void BeginApkDownload()
        {
            if (exiting || updating || apkDownloading) return;
            UpdateAsset asset = pendingApkAsset;
            if (asset == null || !asset.Usable)
            {
                OpenUrl(!string.IsNullOrEmpty(pendingApkUrl) ? pendingApkUrl : UpdateChecker.ReleasesPageUrl);
                return;
            }
            apkDownloading = true;
            balloonApkUpdate = false;
            form.SetUpdateBusy(true, "Скачивание " + SelfUpdater.ApkFileName + "… 0%", 0);
            form.AppendLog("Загрузка нового " + SelfUpdater.ApkFileName + "…");
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string apkPath = "";
                string error = "";
                bool ok;
                try
                {
                    ok = SelfUpdater.DownloadApk(asset, delegate(string text, int pct)
                    {
                        if (!form.IsDisposed) form.SetUpdateProgress(text, pct);
                    }, out apkPath, out error);
                }
                catch (Exception ex)
                {
                    ok = false;
                    error = ex.Message;
                }
                if (form.IsDisposed) return;
                try
                {
                    if (ok) form.BeginInvoke(new Action(OnApkDownloaded));
                    else form.BeginInvoke(new Action<string>(OnApkDownloadFailed), error);
                }
                catch { }
            });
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

        private void RefreshProgramsFromClient()
        {
            if (exiting || form == null || form.IsDisposed) return;
            try { form.RefreshProgramsFromServer(); } catch { }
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
            StopApkWatcher();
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
                if (apkWatcher != null)
                {
                    try { apkWatcher.EnableRaisingEvents = false; apkWatcher.Dispose(); } catch { }
                    apkWatcher = null;
                }
                if (apkWatchTimer != null)
                {
                    try { apkWatchTimer.Stop(); apkWatchTimer.Dispose(); } catch { }
                    apkWatchTimer = null;
                }
                if (web != null) web.Dispose();
                if (server != null) server.Dispose();
                if (tray != null) tray.Dispose();
                if (icon != null) icon.Dispose();
                foreach (Icon old in retiredIcons) { try { old.Dispose(); } catch { } }
                retiredIcons.Clear();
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
        private const int Card1Top = 76;
        private const int Card1H = 152;
        private const int UpdateTop = 82;
        private const int UpdateH = 42;
        private const int UpdateShift = 52;
        private const int QrSize = 132;
        private const int AddBtnW = 224;
        private const int RemoveBtnW = 176;

        private int clientH = 764;
        private int card2Top = 240;
        private int card2H = 168;
        private int progCaptionTop = 424;
        private int progTop = 444;
        private int progBtnTop = 94;
        private int progH = 142;
        private int logCaptionTop = 602;
        private int logTop = 622;
        private int logH = 118;
        private int listItemH = 38;
        private int listH = 78;
        private int listNameH = 17;
        private int listPathH = 16;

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
        private Font fTheme;

        private MonoButton btnCopy;
        private Timer copyTimer;
        private ListBox listPrograms;
        private MonoButton btnAddProgram;
        private MonoButton btnRemoveProgram;
        private TextBox txtLog;
        private bool settingsHover;
        private Timer cursorTimer;
        private Timer backdropTimer;
        private ToolTip tips;
        private Bitmap backdropCache;
        private string backdropCacheKey;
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
        private bool updateApkOnly;
        private bool updateBusy;
        private int updateProgress = -1;
        private string updateUrl = "";
        private string updateText = "";
        private int contentShift;
        private bool cursorOn = true;

        public event Action ProgramsChanged;
        public event Action UpdateRequested;
        public event Action ApkUpdateRequested;
        public event Action SettingsRequested;

        public MainForm(ServerConfig cfg)
        {
            config = cfg;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            SuspendLayout();
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            Text = "PC Deck Server";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Own(Theme.Mono(9f, FontStyle.Regular));
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint, true);
            BuildFonts();
            RecomputeLayout();

            List<string> ips = NetInfo.GetLocalIPv4();
            if (ips.Count > 0) ipText = ips[0] + ":" + config.Port;

            btnCopy = new MonoButton(MonoButtonKind.Accent);
            btnCopy.Text = "КОПИРОВАТЬ";
            btnCopy.Size = new Size(116, 34);
            btnCopy.Click += delegate { CopyTokenFromUi(); };
            Controls.Add(btnCopy);

            listPrograms = new BufferedListBox();
            listPrograms.Size = new Size(412, listH);
            listPrograms.BackColor = Theme.Card;
            listPrograms.ForeColor = Theme.Text;
            listPrograms.BorderStyle = BorderStyle.None;
            listPrograms.DrawMode = DrawMode.OwnerDrawFixed;
            listPrograms.ItemHeight = listItemH;
            listPrograms.IntegralHeight = false;
            listPrograms.HorizontalScrollbar = false;
            listPrograms.TabStop = false;
            listPrograms.DrawItem += DrawProgramItem;
            listPrograms.SelectedIndexChanged += delegate { UpdateProgramButtons(); };
            listPrograms.HandleCreated += delegate { try { SetWindowTheme(listPrograms.Handle, "DarkMode_Explorer", null); } catch { } };
            Controls.Add(listPrograms);

            btnAddProgram = new MonoButton(MonoButtonKind.Accent);
            btnAddProgram.Text = "+  ДОБАВИТЬ ПРОГРАММУ…";
            btnAddProgram.Size = new Size(AddBtnW, 36);
            btnAddProgram.Click += delegate { AddProgramsFromDialog(); };
            Controls.Add(btnAddProgram);

            btnRemoveProgram = new MonoButton(MonoButtonKind.Danger);
            btnRemoveProgram.Text = "УДАЛИТЬ";
            btnRemoveProgram.Size = new Size(RemoveBtnW, 36);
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
            txtLog.Size = new Size(408, logH - 20);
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

            ApplyLayoutMetrics();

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

        private void BuildFonts()
        {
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
            fTheme = Own(Theme.Mono(8f, FontStyle.Bold));
        }

        private static float LineHeight(Graphics g, Font f)
        {
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                return g.MeasureString("АйДдЁёЙ", f, 1000, sf).Height;
            }
        }

        private class InfoLayout
        {
            public float PadL, PadT, MinHeight;
            public float Cap1Y, IpY, Cap2Y, WebY, DividerY, HintsY, HintPitch, NumIndent, NumShift, ColRight, QrX, QrY;
        }

        private InfoLayout MeasureInfoCard(Graphics g, Rectangle rect)
        {
            InfoLayout L = new InfoLayout();
            float capH = LineHeight(g, fCaption);
            float ipH = LineHeight(g, fIp);
            float webH = LineHeight(g, fWeb);
            float hintH = LineHeight(g, fHint);
            float numH = LineHeight(g, fHintNum);
            float numW = TrackedWidth(g, "01", fHintNum, 1.0f);
            bool cut = Theme.Shape == ThemeShape.Chamfer || Theme.Shape == ThemeShape.Oct;
            float padL = cut ? 24f : 22f;
            float padR = 20f;
            float padT = cut ? 18f : 16f;
            float padB = 15f;
            L.PadL = padL;
            L.PadT = padT;
            L.QrX = rect.Right - padR - QrSize;
            L.ColRight = L.QrX - 12f;
            L.NumIndent = numW + 6f;
            L.NumShift = (hintH - numH) / 2f;
            float y = rect.Y + padT;
            L.Cap1Y = y; y += capH + 1.5f;
            L.IpY = y; y += ipH + 9f;
            L.Cap2Y = y; y += capH + 1.5f;
            L.WebY = y; y += webH + 6f;
            L.DividerY = y; y += 8f;
            L.HintsY = y;
            L.HintPitch = hintH + 4.5f;
            float hintsBottom = L.HintsY + 3f * L.HintPitch + hintH;
            L.MinHeight = hintsBottom - rect.Y + padB;
            L.QrY = rect.Y + padT;
            if (rect.Height > 0)
            {
                float centered = rect.Y + (rect.Height - QrSize) / 2f;
                if (centered > L.QrY) L.QrY = centered;
            }
            return L;
        }

        private void RecomputeLayout()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                card2Top = Card1Top + Card1H + 12;
                InfoLayout info = MeasureInfoCard(g, new Rectangle(MarginX, card2Top, CardW, 0));
                card2H = (int)Math.Ceiling(info.MinHeight);

                listNameH = TextRenderer.MeasureText("АйДд", fName, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Height;
                listPathH = TextRenderer.MeasureText("АйДд", fPath, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Height;
                if (listNameH < 12) listNameH = 12;
                if (listPathH < 12) listPathH = 12;
                listItemH = Math.Max(38, 3 + listNameH + listPathH + 3);
                listH = listItemH * 2 + 2;

                progCaptionTop = card2Top + card2H + 16;
                progTop = progCaptionTop + 20;
                progBtnTop = 8 + listH + 7;
                progH = progBtnTop + 36 + 12;

                logCaptionTop = progTop + progH + 16;
                logTop = logCaptionTop + 20;
                logH = 118;
                clientH = logTop + logH + 26;
            }
        }

        private void ApplyLayoutMetrics()
        {
            if (listPrograms != null)
            {
                listPrograms.ItemHeight = listItemH;
                listPrograms.Size = new Size(412, listH);
            }
            if (btnAddProgram != null) btnAddProgram.Size = new Size(AddBtnW, 36);
            if (btnRemoveProgram != null) btnRemoveProgram.Size = new Size(RemoveBtnW, 36);
            if (txtLog != null) txtLog.Size = new Size(408, logH - 20);
            LayoutControls();
            int h = clientH + contentShift;
            if (ClientSize.Width != ClientW || ClientSize.Height != h) ClientSize = new Size(ClientW, h);
        }

        private static Color CaptionColor
        {
            get { return MixColor(Theme.Muted, Theme.Text2, 0.6f); }
        }

        private static Color HintColor
        {
            get { return MixColor(Theme.Text2, Theme.Text, 0.45f); }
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
            if (listPrograms != null) listPrograms.Location = new Point(MarginX + 10, progTop + 8 + dy);
            if (btnAddProgram != null) btnAddProgram.Location = new Point(MarginX + 12, progTop + progBtnTop + dy);
            if (btnRemoveProgram != null) btnRemoveProgram.Location = new Point(MarginX + 12 + AddBtnW + 8, progTop + progBtnTop + dy);
            if (txtLog != null) txtLog.Location = new Point(MarginX + 12, logTop + 10 + dy);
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

        private static SolidBrush[] DotBrushes = CreateDotBrushes();

        private static SolidBrush[] CreateDotBrushes()
        {
            int baseR = Theme.Accent.R + (int)Math.Round((255 - Theme.Accent.R) * 0.3);
            int baseG = Theme.Accent.G + (int)Math.Round((255 - Theme.Accent.G) * 0.3);
            int baseB = Theme.Accent.B + (int)Math.Round((255 - Theme.Accent.B) * 0.3);
            SolidBrush[] arr = new SolidBrush[DotLevels];
            for (int i = 0; i < DotLevels; i++)
            {
                float v = i / (float)(DotLevels - 1);
                float mix = v * v;
                int alpha = (int)Math.Round(13 + 122 * Math.Pow(v, 0.85));
                int r = (int)Math.Round(255 - (255 - baseR) * mix);
                int gr = (int)Math.Round(255 - (255 - baseG) * mix);
                int b = (int)Math.Round(255 - (255 - baseB) * mix);
                arr[i] = new SolidBrush(Color.FromArgb(Math.Min(255, alpha), r, gr, b));
            }
            return arr;
        }

        private static void RebuildDotBrushes()
        {
            SolidBrush[] old = DotBrushes;
            DotBrushes = CreateDotBrushes();
            if (old != null)
            {
                foreach (SolidBrush b in old) { try { b.Dispose(); } catch { } }
            }
        }

        private static float DotPhase(int gx, int gy)
        {
            uint hsh = (uint)(gx * 374761393 + gy * 668265263);
            hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
            hsh ^= hsh >> 16;
            return (hsh & 1023u) * (6.2831853f / 1024f);
        }

        private static float Hash(int n)
        {
            uint hsh = unchecked((uint)(n * 374761393));
            hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
            hsh ^= hsh >> 16;
            return (hsh & 0xFFFFu) / 65535f;
        }

        private static Color MixColor(Color a, Color b, float k)
        {
            if (k <= 0f) return a;
            if (k >= 1f) return b;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * k),
                (int)Math.Round(a.R + (b.R - a.R) * k),
                (int)Math.Round(a.G + (b.G - a.G) * k),
                (int)Math.Round(a.B + (b.B - a.B) * k));
        }

        private void EnsureBackdropCache(int w, int h)
        {
            string key = Themes.CurrentId + "|" + Theme.Backdrop;
            if (backdropCache != null && backdropCache.Width == w && backdropCache.Height == h && backdropCacheKey == key) return;
            if (backdropCache != null) { try { backdropCache.Dispose(); } catch { } backdropCache = null; }
            backdropCacheKey = key;
            Bitmap bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.Clear(Theme.Bg);
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                switch (Theme.Backdrop)
                {
                    case BackdropKind.Scan:
                        DrawScanBackdropStatic(bg, w, h);
                        break;
                    case BackdropKind.Crt:
                        DrawCrtBackdropStatic(bg, w, h);
                        break;
                    case BackdropKind.Grid:
                        DrawGridBackdropStatic(bg, w, h);
                        break;
                    case BackdropKind.Embers:
                        DrawEmbersBackdropStatic(bg, w, h);
                        break;
                    default:
                        DrawGlow(bg, new RectangleF(w * 0.82f - 320f, -230f, 640f, 480f), Theme.Alpha(Theme.Glow, 46));
                        DrawGlow(bg, new RectangleF(-190f, -170f, 440f, 380f), Theme.Alpha(Theme.Glow, 18));
                        break;
                }
            }
            backdropCache = bmp;
        }

        private static void DrawScanBackdropStatic(Graphics g, int w, int h)
        {
            using (Pen grid = new Pen(Color.FromArgb(9, 255, 255, 255), 1f))
            {
                for (int x = 0; x < w; x += 24) g.DrawLine(grid, x, 0, x, h);
                for (int y = 0; y < h; y += 24) g.DrawLine(grid, 0, y, w, y);
            }
            using (Pen mark = new Pen(Theme.Alpha(Theme.Accent, 58), 1f))
            {
                for (int y = 96; y < h; y += 96)
                {
                    for (int x = 96; x < w; x += 96)
                    {
                        g.DrawLine(mark, x - 5, y, x + 5, y);
                        g.DrawLine(mark, x, y - 5, x, y + 5);
                    }
                }
            }
        }

        private static void DrawCrtBackdropStatic(Graphics g, int w, int h)
        {
            DrawGlow(g, new RectangleF(w * 0.5f - 330f, h * 0.5f - 260f, 660f, 520f), Theme.Alpha(Theme.Glow, 26));
            using (SolidBrush line = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                for (int y = 0; y < h; y += 3) g.FillRectangle(line, 0, y, w, 1);
            }
            int ev = Math.Min(140, Math.Max(40, h / 5));
            int eh = Math.Min(120, Math.Max(36, w / 4));
            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, w, ev), Color.FromArgb(110, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), LinearGradientMode.Vertical))
                g.FillRectangle(lg, 0, 0, w, ev);
            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, h - ev, w, ev), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(110, 0, 0, 0), LinearGradientMode.Vertical))
                g.FillRectangle(lg, 0, h - ev, w, ev);
            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, eh, h), Color.FromArgb(90, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), LinearGradientMode.Horizontal))
                g.FillRectangle(lg, 0, 0, eh, h);
            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(w - eh, 0, eh, h), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(90, 0, 0, 0), LinearGradientMode.Horizontal))
                g.FillRectangle(lg, w - eh, 0, eh, h);
        }

        private static void DrawGridBackdropStatic(Graphics g, int w, int h)
        {
            float hy = h * 0.40f;
            float depth = h - hy;
            DrawGlow(g, new RectangleF(w * 0.5f - w * 0.65f, hy - h * 0.20f, w * 1.3f, h * 0.42f), Theme.Alpha(Theme.Glow, 60));
            if (depth > 1f)
            {
                using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, (int)hy, w, (int)depth), Theme.Alpha(Theme.Accent, 18), Theme.Alpha(Theme.Accent, 0), LinearGradientMode.Vertical))
                    g.FillRectangle(lg, 0, hy, w, depth);
            }
            // static star dust above horizon
            for (int i = 0; i < 90; i++)
            {
                float sx = Hash(i * 7 + 1) * w;
                float sy = Hash(i * 7 + 2) * hy * 0.94f;
                float sr = 0.5f + Hash(i * 7 + 3) * 0.9f;
                int sa = 28 + (int)(Hash(i * 7 + 4) * 56f);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(sa, 255, 255, 255)))
                    g.FillEllipse(sb, sx - sr, sy - sr, sr * 2f, sr * 2f);
            }
            using (Pen hp = new Pen(Theme.Alpha(Theme.Accent, 150), 1.6f))
                g.DrawLine(hp, 0, hy, w, hy);
        }

        private static void DrawEmbersBackdropStatic(Graphics g, int w, int h)
        {
            DrawGlow(g, new RectangleF(w * 0.5f - 300f, h - 170f, 600f, 340f), Theme.Alpha(Theme.Glow, 46));
            DrawGlow(g, new RectangleF(w * 0.72f - 220f, -190f, 440f, 360f), Theme.Alpha(Theme.Glow, 22));
        }

        private void DrawBackdrop(Graphics g, int w, int h, float t)
        {
            EnsureBackdropCache(w, h);
            g.DrawImageUnscaled(backdropCache, 0, 0);
            SmoothingMode old = g.SmoothingMode;
            switch (Theme.Backdrop)
            {
                case BackdropKind.Scan:
                    DrawScanBackdropDynamic(g, w, h, t);
                    break;
                case BackdropKind.Crt:
                    DrawCrtBackdropDynamic(g, w, h, t);
                    break;
                case BackdropKind.Grid:
                    DrawGridBackdropDynamic(g, w, h, t);
                    break;
                case BackdropKind.Embers:
                    DrawEmbersBackdropDynamic(g, w, h, t);
                    break;
                default:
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
                    break;
            }
            g.SmoothingMode = old;
        }

        private static void DrawScanBackdropDynamic(Graphics g, int w, int h, float t)
        {
            g.SmoothingMode = SmoothingMode.None;
            float period = 3.4f;
            float phase = (t / period) % 1f;
            if (phase < 0f) phase += 1f;
            float yb = phase * (h + 180f) - 90f;
            int trailH = 96;
            Rectangle trail = new Rectangle(0, (int)Math.Round(yb) - trailH, w, trailH);
            if (trail.Bottom > 0 && trail.Y < h)
            {
                using (LinearGradientBrush lg = new LinearGradientBrush(trail, Theme.Alpha(Theme.Accent, 0), Theme.Alpha(Theme.Accent, 30), LinearGradientMode.Vertical))
                    g.FillRectangle(lg, trail);
            }
            int yi = (int)Math.Round(yb);
            using (SolidBrush lead = new SolidBrush(Theme.Alpha(Theme.Accent, 150)))
                g.FillRectangle(lead, 0, yi, w, 3);
            using (SolidBrush thin = new SolidBrush(Theme.Alpha(Theme.Accent, 60)))
                g.FillRectangle(thin, 0, yi - 14, w, 1);
            int cols = w / 24;
            int rows = h / 24 + 1;
            using (SolidBrush db = new SolidBrush(Theme.Accent))
            {
                for (int gy = 0; gy < rows; gy++)
                {
                    for (int gx = 0; gx < cols; gx++)
                    {
                        float r = Hash(gx * 131 + gy * 977 + 17);
                        if (r >= 0.045f) continue;
                        float blink = (float)Math.Sin(t * (1.4f + r * 40f) + r * 91f);
                        if (blink <= 0.35f) continue;
                        int ba = (int)(40f + 110f * blink);
                        if (ba > 255) ba = 255;
                        db.Color = Theme.Alpha(Theme.Accent, ba);
                        g.FillRectangle(db, gx * 24 + 9, gy * 24 + 9, 6, 6);
                    }
                }
            }
        }

        private static void DrawCrtBackdropDynamic(Graphics g, int w, int h, float t)
        {
            g.SmoothingMode = SmoothingMode.None;
            float period = 6.8f;
            float phase = (t / period) % 1f;
            if (phase < 0f) phase += 1f;
            float yd = phase * (h + 260f) - 130f;
            int bandH = 140;
            Rectangle band = new Rectangle(0, (int)Math.Round(yd) - bandH / 2, w, bandH);
            if (band.Bottom > 0 && band.Y < h)
            {
                using (LinearGradientBrush lg = new LinearGradientBrush(band, Theme.Alpha(Theme.Accent, 0), Theme.Alpha(Theme.Accent, 0), LinearGradientMode.Vertical))
                {
                    ColorBlend blend = new ColorBlend(3);
                    blend.Colors = new Color[]
                    {
                        Theme.Alpha(Theme.Accent, 0),
                        Theme.Alpha(Theme.Accent, 22),
                        Theme.Alpha(Theme.Accent, 0)
                    };
                    blend.Positions = new float[] { 0f, 0.5f, 1f };
                    lg.InterpolationColors = blend;
                    g.FillRectangle(lg, band);
                }
            }
            using (Pen cl = new Pen(Theme.Alpha(Theme.Accent, 45), 1f))
                g.DrawLine(cl, 0, yd, w, yd);
        }

        private static void DrawGridBackdropDynamic(Graphics g, int w, int h, float t)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float hy = h * 0.40f;
            float depth = h - hy;
            float cx = w * 0.5f;
            using (SolidBrush sb = new SolidBrush(Color.White))
            {
                for (int i = 0; i < 16; i++)
                {
                    float sx = Hash(i * 11 + 3) * w;
                    float sy = Hash(i * 11 + 7) * hy * 0.9f;
                    float ph = Hash(i * 11 + 5) * 6.2831853f;
                    float tw = 0.5f + 0.5f * (float)Math.Sin(t * (1.2f + Hash(i * 11 + 9) * 2.2f) + ph);
                    tw *= tw;
                    int sa = (int)(170f * tw);
                    if (sa < 8) continue;
                    sb.Color = Color.FromArgb(sa, 255, 255, 255);
                    float r = 0.8f + Hash(i * 11 + 1) * 1.0f;
                    g.FillEllipse(sb, sx - r, sy - r, r * 2f, r * 2f);
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float d = ((i / 16f) + t * 0.16f) % 1f;
                if (d < 0f) d += 1f;
                float y = hy + depth * (float)Math.Pow(d, 2.15);
                int la = (int)Math.Round(22f + 120f * d);
                if (la > 255) la = 255;
                using (Pen p = new Pen(Theme.Alpha(Theme.Accent, la), 1f))
                    g.DrawLine(p, 0, y, w, y);
            }
            using (Pen vp = new Pen(Theme.Alpha(Theme.Accent, 74), 1f))
            {
                for (int k = -14; k <= 14; k++)
                {
                    float xb = cx + k * 54f;
                    float xt = cx + (xb - cx) * 0.08f;
                    g.DrawLine(vp, xt, hy, xb, h);
                }
            }
        }

        private static void DrawEmbersBackdropDynamic(Graphics g, int w, int h, float t)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush halo = new SolidBrush(Theme.Accent))
            using (SolidBrush cb = new SolidBrush(Theme.Accent))
            {
                for (int i = 0; i < 56; i++)
                {
                    float h1 = Hash(i * 5 + 1);
                    float h2 = Hash(i * 5 + 2);
                    float h3 = Hash(i * 5 + 3);
                    float h4 = Hash(i * 5 + 4);
                    float speed = 0.055f + 0.09f * h3;
                    float rise = (t * speed + h1) % 1f;
                    if (rise < 0f) rise += 1f;
                    float y = h + 12f - rise * (h + 36f);
                    float x = h1 * w + (float)Math.Sin(t * (0.5f + h2 * 0.9f) + h4 * 6.2831853f) * (8f + 26f * h2) + rise * (h3 - 0.5f) * 60f;
                    float size = 1.1f + 2.4f * h2 * (0.35f + 0.65f * rise);
                    float fade = (float)Math.Sin(Math.PI * rise);
                    if (fade < 0f) fade = 0f;
                    int alpha = (int)Math.Round(200f * fade * (0.35f + 0.65f * h4));
                    if (alpha < 4) continue;
                    if (alpha > 255) alpha = 255;
                    float hs = size * 2.6f;
                    halo.Color = Theme.Alpha(Theme.Accent, alpha / 5);
                    g.FillEllipse(halo, x - hs * 0.5f, y - hs * 0.5f, hs, hs);
                    cb.Color = Theme.Alpha(MixColor(Theme.Accent, Theme.Bright, h4 * 0.7f), alpha);
                    g.FillEllipse(cb, x - size * 0.5f, y - size * 0.5f, size, size);
                }
            }
        }

        private static void DrawCard(Graphics g, Rectangle rect, float radius, int glowAlpha, Color fill)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rf = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f);
            using (GraphicsPath path = IconFactory.ShapePath(rf, radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                if (glowAlpha > 0)
                {
                    Region oldClip = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    Rectangle glowRect = new Rectangle(rect.X, rect.Y, rect.Width, 110);
                    using (LinearGradientBrush lg = new LinearGradientBrush(glowRect, Theme.Alpha(Theme.Accent, glowAlpha), Theme.Alpha(Theme.Accent, 0), LinearGradientMode.Vertical))
                    {
                        g.FillRectangle(lg, glowRect);
                    }
                    g.Clip = oldClip;
                }
                using (Pen p = new Pen(Theme.Line, 1f)) g.DrawPath(p, path);
            }
            IconFactory.Decorate(g, rf, radius, Theme.Accent, Theme.Alpha(Theme.Accent, 70));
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

        private static float PlainWidth(Graphics g, string text, Font font)
        {
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                return g.MeasureString(text, font, 1000, sf).Width;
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
                        using (SolidBrush glow = new SolidBrush(Theme.Alpha(Theme.Accent, 20)))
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
                using (SolidBrush bright = new SolidBrush(Theme.Bright))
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
            DrawSettingsButton(g);

            if (updateVisible) DrawUpdateBanner(g);

            int dy = contentShift;
            DrawCodeCard(g, dy);
            DrawInfoCard(g, dy);
            DrawProgCard(g, dy);
            DrawLogCard(g, dy);
        }

        private Rectangle SettingsButtonRect
        {
            get { return new Rectangle(MarginX + CardW - 132, 14, 132, 28); }
        }

        private void DrawSettingsButton(Graphics g)
        {
            Rectangle r = SettingsButtonRect;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            using (GraphicsPath path = IconFactory.ShapePath(rf, 11f))
            {
                using (SolidBrush b = new SolidBrush(settingsHover ? Color.FromArgb(22, 255, 255, 255) : Color.FromArgb(9, 255, 255, 255))) g.FillPath(b, path);
                using (Pen p = new Pen(settingsHover ? Theme.Line2 : Theme.Line, 1f)) g.DrawPath(p, path);
            }
            IconFactory.Decorate(g, rf, 11f, Theme.Accent, Theme.Alpha(Theme.Accent, 80));
            g.SmoothingMode = old;
            string text = "НАСТРОЙКИ";
            float tw;
            using (StringFormat mf = new StringFormat(StringFormat.GenericTypographic))
            {
                mf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                tw = g.MeasureString(text, fTheme, 1000, mf).Width;
            }
            float icon = 14f;
            float gap = 6f;
            float total = icon + gap + tw;
            float sx = r.X + (r.Width - total) / 2f;
            float sy = r.Y + (r.Height - icon) / 2f;
            PixelIcons.Draw(g, "⚙", new RectangleF(sx, sy, icon, icon), settingsHover ? Theme.Accent : Theme.Text2);
            using (SolidBrush tb = new SolidBrush(settingsHover ? Theme.Text : Theme.Text2))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(text, fTheme, tb, new RectangleF(sx + icon + gap, r.Y + 0.5f, tw + 2f, r.Height), sf);
            }
        }

        public void RefreshThemeUi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(RefreshThemeUi)); } catch { }
                return;
            }
            if (backdropCache != null) { try { backdropCache.Dispose(); } catch { } backdropCache = null; }
            Font[] oldFonts = ownedFonts.ToArray();
            ownedFonts.Clear();
            Font = Own(Theme.Mono(9f, FontStyle.Regular));
            BuildFonts();
            RecomputeLayout();
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            if (btnCopy != null) btnCopy.RefreshTheme();
            if (btnAddProgram != null) btnAddProgram.RefreshTheme();
            if (btnRemoveProgram != null) btnRemoveProgram.RefreshTheme();
            if (listPrograms != null)
            {
                listPrograms.BackColor = Theme.Card;
                listPrograms.ForeColor = Theme.Text;
                listPrograms.Invalidate();
            }
            if (txtLog != null)
            {
                txtLog.BackColor = Theme.LogBg;
                txtLog.ForeColor = Theme.LogText;
                txtLog.Font = fLog;
            }
            webColor = webText.StartsWith("http") ? Theme.Accent : Theme.Muted;
            RebuildDotBrushes();
            ApplyLayoutMetrics();
            foreach (Font f in oldFonts) { try { f.Dispose(); } catch { } }
            Invalidate(true);
        }

        private void DrawUpdateBanner(Graphics g)
        {
            Rectangle rect = UpdateBannerRect;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF urf = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f);
            using (GraphicsPath path = IconFactory.ShapePath(urf, 13f))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(rect,
                    Theme.Alpha(Theme.Accent, updateHover ? 40 : 28), Theme.Alpha(Theme.Accent, 10), LinearGradientMode.Vertical))
                {
                    g.FillPath(bg, path);
                }
                using (Pen p = new Pen(Theme.Alpha(Theme.Accent, updateHover ? 180 : 96), 1f)) g.DrawPath(p, path);
                if (updateProgress > 0)
                {
                    int pct = Math.Min(100, updateProgress);
                    Region oldClip = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    using (SolidBrush pb = new SolidBrush(Theme.Alpha(Theme.Accent, 210)))
                    {
                        int barW = (int)Math.Round((rect.Width - 2) * pct / 100f);
                        g.FillRectangle(pb, rect.X + 1, rect.Bottom - 4, barW, 3);
                    }
                    g.Clip = oldClip;
                }
            }
            IconFactory.Decorate(g, urf, 13f, Theme.Accent, Theme.Alpha(Theme.Accent, 90));
            RectangleF gb = new RectangleF(rect.X + 12, rect.Y + 9, 24, 24);
            using (GraphicsPath gp = IconFactory.ShapePath(gb, 7f))
            {
                using (SolidBrush b = new SolidBrush(Theme.Alpha(Theme.Accent, 28))) g.FillPath(b, gp);
                using (Pen p = new Pen(Theme.Alpha(Theme.Accent, 120), 1f)) g.DrawPath(p, gp);
            }
            PixelIcons.Draw(g, updateBusy ? "🔄" : "↑", new RectangleF(gb.X + 5, gb.Y + 5, 14, 14), Theme.Accent);
            g.SmoothingMode = old;
            float bannerY = rect.Y + (rect.Height - LineHeight(g, fBanner)) / 2f;
            string txt = FitText(g, updateText, fBanner, rect.Width - 86);
            DrawPlain(g, txt, fBanner, Theme.Bright, rect.X + 46, bannerY);
            if (!updateBusy) DrawPlain(g, "→", fBanner, Theme.Accent, rect.Right - 30, bannerY);
        }

        private void DrawCodeCard(Graphics g, int dy)
        {
            Rectangle rect = new Rectangle(MarginX, Card1Top + dy, CardW, Card1H);
            DrawCard(g, rect, 18f, 18, Theme.Card);
            float x = rect.X + 20f;
            float y = rect.Y;
            DrawTracked(g, "КОД ПОДКЛЮЧЕНИЯ", fCaption, CaptionColor, x, y + 15, 1.6f);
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
            DrawTrackedRight(g, "ПОДКЛЮЧЕНО УСТРОЙСТВ: " + authCount, fDevices, authCount > 0 ? Theme.Lime : CaptionColor, rect.Right - 20, y + 117, 1.0f);
        }

        private void DrawInfoCard(Graphics g, int dy)
        {
            Rectangle rect = new Rectangle(MarginX, card2Top + dy, CardW, card2H);
            DrawCard(g, rect, 18f, 14, Theme.Card);
            InfoLayout L = MeasureInfoCard(g, rect);
            float x = rect.X + L.PadL;
            float colW = L.ColRight - x;

            DrawTracked(g, "IP КОМПЬЮТЕРА", fCaption, CaptionColor, x, L.Cap1Y, 1.6f);
            DrawPlain(g, FitText(g, ipText, fIp, colW), fIp, Theme.Text, x, L.IpY);

            DrawTracked(g, "ВЕБ-ПУЛЬТ", fCaption, CaptionColor, x, L.Cap2Y, 1.6f);
            DrawPlain(g, FitText(g, webText, fWeb, colW), fWeb, webColor, x, L.WebY);

            float divY = (float)Math.Floor(L.DividerY) + 0.5f;
            using (Pen dp = new Pen(Theme.Alpha(Theme.Text2, 34), 1f))
            {
                dp.Alignment = PenAlignment.Center;
                g.DrawLine(dp, x, divY, L.ColRight, divY);
            }

            string[] hints = new string[]
            {
                "Телефон и ПК — в одной сети Wi-Fi.",
                "iPhone: наведите камеру на QR-код.",
                "Android: PCDeck.apk → «Найти ПК».",
                "Брандмауэр: разрешите доступ."
            };
            float hintW = L.ColRight - (x + L.NumIndent);
            for (int i = 0; i < hints.Length; i++)
            {
                float hy = L.HintsY + i * L.HintPitch;
                DrawTracked(g, "0" + (i + 1), fHintNum, Theme.Accent, x, hy + L.NumShift, 1.0f);
                DrawPlain(g, FitText(g, hints[i], fHint, hintW), fHint, HintColor, x + L.NumIndent, hy);
            }

            if (qrBitmap != null)
            {
                RectangleF qr = new RectangleF(L.QrX, L.QrY, QrSize, QrSize);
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
            DrawTracked(g, "ПРОГРАММЫ НА ТЕЛЕФОНЕ", fCaption, CaptionColor, MarginX + 2, progCaptionTop + dy, 1.6f);
            Rectangle rect = new Rectangle(MarginX, progTop + dy, CardW, progH);
            DrawCard(g, rect, 18f, 10, Theme.Card);
            if (programsCount == 0)
            {
                string empty = FitText(g, "Пока пусто — нажмите «Добавить программу…»", fEmpty, CardW - 40);
                float ew = PlainWidth(g, empty, fEmpty);
                float eh = LineHeight(g, fEmpty);
                float ey = rect.Y + 8 + (listH - eh) / 2f;
                DrawPlain(g, empty, fEmpty, HintColor, rect.X + (CardW - ew) / 2f, ey);
            }
        }

        private void DrawLogCard(Graphics g, int dy)
        {
            DrawTracked(g, "ЖУРНАЛ", fCaption, CaptionColor, MarginX + 2, logCaptionTop + dy, 1.6f);
            Rectangle rect = new Rectangle(MarginX, logTop + dy, CardW, logH);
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
                using (GraphicsPath path = IconFactory.ShapePath(sr, 11f))
                {
                    using (SolidBrush b = new SolidBrush(Theme.Alpha(Theme.Accent, 24))) g.FillPath(b, path);
                    using (Pen p = new Pen(Theme.Alpha(Theme.Accent, 72), 1f)) g.DrawPath(p, path);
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
            TextRenderer.DrawText(g, name, fName, new Rectangle(r.X + 46, r.Y + 3, r.Width - 56, listNameH), Theme.Text,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, item.Path, fPath, new Rectangle(r.X + 46, r.Y + 3 + listNameH, r.Width - 56, listPathH), CaptionColor,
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

        public void RefreshProgramsFromServer()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(RefreshProgramsFromServer)); } catch { }
                return;
            }
            RefreshPrograms();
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
            updateApkOnly = false;
            updateBusy = false;
            updateProgress = -1;
            updateText = selfUpdate
                ? "Обновить до " + version + " — скачать и установить"
                : "Вышла новая версия " + version + " — скачать с GitHub";
            if (!updateVisible)
            {
                updateVisible = true;
                contentShift = UpdateShift;
                ClientSize = new Size(ClientW, clientH + UpdateShift);
                LayoutControls();
            }
            Invalidate();
        }

        public void ShowApkUpdateBanner(string version, string url)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, string>(ShowApkUpdateBanner), version, url); } catch { }
                return;
            }
            string v = (version ?? "").Trim();
            updateUrl = url ?? "";
            updateSelfUpdate = false;
            updateApkOnly = true;
            updateBusy = false;
            updateProgress = -1;
            updateText = v.Length > 0
                ? "Вышел новый APK " + v + " — скачать"
                : "Вышел новый APK — скачать";
            if (!updateVisible)
            {
                updateVisible = true;
                contentShift = UpdateShift;
                ClientSize = new Size(ClientW, clientH + UpdateShift);
                LayoutControls();
            }
            Invalidate();
        }

        public void HideUpdateBanner()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(HideUpdateBanner)); } catch { }
                return;
            }
            if (!updateVisible) return;
            updateVisible = false;
            updateHover = false;
            updateBusy = false;
            updateSelfUpdate = false;
            updateApkOnly = false;
            updateProgress = -1;
            updateText = "";
            updateUrl = "";
            contentShift = 0;
            Cursor = Cursors.Default;
            if (ClientSize.Width != ClientW || ClientSize.Height != clientH)
                ClientSize = new Size(ClientW, clientH);
            LayoutControls();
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
            updateApkOnly = false;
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
                Invalidate(UpdateBannerRect);
            }
            bool sh = SettingsButtonRect.Contains(e.Location);
            if (sh != settingsHover)
            {
                settingsHover = sh;
                Invalidate(SettingsButtonRect);
            }
            Cursor = (hov || sh) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (updateHover || settingsHover)
            {
                updateHover = false;
                settingsHover = false;
                Cursor = Cursors.Default;
                Invalidate(UpdateBannerRect);
                Invalidate(SettingsButtonRect);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (SettingsButtonRect.Contains(e.Location))
            {
                Action handler = SettingsRequested;
                if (handler != null) handler();
                return;
            }
            if (!updateVisible || updateBusy || !UpdateBannerRect.Contains(e.Location)) return;
            if (updateSelfUpdate)
            {
                Action handler = UpdateRequested;
                if (handler != null) handler();
            }
            else if (updateApkOnly)
            {
                Action handler = ApkUpdateRequested;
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
