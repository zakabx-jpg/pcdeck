using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

namespace PcDeck
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(11, 15, 20);
        public static readonly Color Panel = Color.FromArgb(21, 27, 36);
        public static readonly Color ButtonBg = Color.FromArgb(30, 42, 54);
        public static readonly Color ButtonHover = Color.FromArgb(38, 54, 72);
        public static readonly Color LogBg = Color.FromArgb(10, 15, 21);
        public static readonly Color Text = Color.FromArgb(248, 250, 252);
        public static readonly Color Muted = Color.FromArgb(148, 163, 184);
        public static readonly Color Accent = Color.FromArgb(52, 211, 153);
        public static readonly Color AccentDark = Color.FromArgb(16, 185, 129);
        public static readonly Color LogText = Color.FromArgb(203, 213, 225);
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
                    using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, size, size), Theme.Accent, Theme.AccentDark, 45f))
                    {
                        g.FillPath(brush, path);
                    }
                    using (SolidBrush white = new SolidBrush(Color.White))
                    {
                        float r = size * 0.075f;
                        float[] xs = new float[] { size * 0.33f, size * 0.5f, size * 0.67f };
                        float[] ys = new float[] { size * 0.40f, size * 0.60f };
                        foreach (float y in ys)
                        {
                            foreach (float x in xs)
                            {
                                g.FillEllipse(white, x - r, y - r, r * 2f, r * 2f);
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
            menu.Items.Add("Выход", null, delegate { ExitApp(); });

            tray = new NotifyIcon();
            tray.Icon = icon;
            tray.Text = "PC Deck Server · порт " + cfg.Port;
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowForm(); };
            tray.BalloonTipClicked += delegate { OpenUrl(balloonUrl); };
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
                form.Hide();
                if (!balloonShown && tray != null)
                {
                    balloonShown = true;
                    tray.ShowBalloonTip(2500, "PC Deck работает в трее",
                        "Сервер не остановлен. Код подключения: " + config.Token,
                        ToolTipIcon.Info);
                }
                return;
            }
            exiting = true;
            StopUpdateTimer();
            server.Stop();
            web.Stop();
            if (tray != null) tray.Visible = false;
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
            if (exiting || form.IsDisposed) return;
            if (info == null) info = new UpdateInfo();
            if (!info.Ok)
            {
                if (manual)
                {
                    form.AppendLog("Не удалось проверить обновления: " + info.Error);
                    ShowBalloon(null, "Не удалось проверить обновления",
                        "Проверьте подключение к интернету.", ToolTipIcon.Warning);
                }
                return;
            }
            if (info.Available)
            {
                updateFound = true;
                StopUpdateTimer();
                form.ShowUpdateBanner(info.Version, info.Url);
                form.AppendLog("Вышла новая версия " + info.Version + ": " + info.Url);
                ShowBalloon(info.Url, "Доступна новая версия PC Deck " + info.Version,
                    "Нажмите, чтобы открыть страницу загрузки на GitHub.", ToolTipIcon.Info);
            }
            else if (manual)
            {
                form.AppendLog("Обновлений нет: установлена последняя версия " + UpdateChecker.CurrentVersion);
                ShowBalloon(null, "Обновлений нет",
                    "Установлена последняя версия PC Deck " + UpdateChecker.CurrentVersion + ".", ToolTipIcon.Info);
            }
        }

        private void ShowBalloon(string url, string title, string text, ToolTipIcon icon)
        {
            balloonUrl = url;
            if (tray == null) return;
            try { tray.ShowBalloonTip(url != null ? 8000 : 4000, title, text, icon); } catch { }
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
        private readonly ServerConfig config;
        private readonly List<string> recentLogs = new List<string>();
        private Label lblDevices;
        private Label lblWeb;
        private ToolTip webTip;
        private Panel qrPanel;
        private PictureBox picQr;
        private TextBox txtLog;
        private Button btnCopy;
        private Timer copyTimer;
        private ListBox listPrograms;
        private Label lblProgramsEmpty;
        private Button btnAddProgram;
        private Button btnRemoveProgram;
        private Font emojiFont;
        private Font progNameFont;
        private Font progPathFont;
        private Button btnUpdate;
        private List<Control> shiftOnUpdate;
        private const int UpdateBannerTop = 82;
        private const int UpdateBannerHeight = 42;
        private const int UpdateBannerShift = 52;

        public event Action ProgramsChanged;

        public MainForm(ServerConfig cfg)
        {
            config = cfg;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            SuspendLayout();

            Text = "PC Deck Server";
            ClientSize = new Size(480, 764);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9.75f);
            DoubleBuffered = true;

            Label lblTitle = MakeLabel("PC DECK", 20f, FontStyle.Bold, Theme.Text, 24, 16);
            Controls.Add(lblTitle);
            Label lblSub = MakeLabel("Пульт управления компьютером с телефона", 9.5f, FontStyle.Regular, Theme.Muted, 26, 54);
            Controls.Add(lblSub);

            Panel card = new Panel();
            card.BackColor = Theme.Panel;
            card.Location = new Point(24, 92);
            card.Size = new Size(432, 162);
            card.Resize += delegate { ApplyRounded(card, 18); };
            Controls.Add(card);

            Label lblStatus = MakeLabel("●  СЕРВЕР ЗАПУЩЕН", 8.25f, FontStyle.Bold, Theme.Accent, 20, 16);
            card.Controls.Add(lblStatus);

            Label lblCodeCaption = MakeLabel("КОД ПОДКЛЮЧЕНИЯ", 8.25f, FontStyle.Bold, Theme.Muted, 20, 44);
            card.Controls.Add(lblCodeCaption);

            Label lblToken = MakeLabel(config.Token, 28f, FontStyle.Bold, Theme.Text, 18, 58);
            lblToken.Font = new Font("Consolas", 28f, FontStyle.Bold);
            card.Controls.Add(lblToken);

            btnCopy = new Button();
            btnCopy.Text = "Копировать";
            btnCopy.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnCopy.ForeColor = Theme.Accent;
            btnCopy.BackColor = Theme.ButtonBg;
            btnCopy.FlatStyle = FlatStyle.Flat;
            btnCopy.FlatAppearance.BorderSize = 0;
            btnCopy.FlatAppearance.MouseOverBackColor = Theme.ButtonHover;
            btnCopy.FlatAppearance.MouseDownBackColor = Theme.ButtonHover;
            btnCopy.Location = new Point(298, 74);
            btnCopy.Size = new Size(114, 36);
            btnCopy.Cursor = Cursors.Hand;
            btnCopy.TabStop = false;
            btnCopy.Click += delegate { CopyTokenFromUi(); };
            card.Controls.Add(btnCopy);

            lblDevices = MakeLabel("Подключено устройств: 0", 10f, FontStyle.Regular, Theme.Text, 20, 122);
            card.Controls.Add(lblDevices);

            Panel info = new Panel();
            info.BackColor = Theme.Panel;
            info.Location = new Point(24, 270);
            info.Size = new Size(432, 168);
            info.Resize += delegate { ApplyRounded(info, 18); };
            Controls.Add(info);

            List<string> ips = NetInfo.GetLocalIPv4();
            string ipText;
            if (ips.Count == 0)
            {
                ipText = "IP не определён";
            }
            else
            {
                ipText = "IP:  " + ips[0] + ":" + config.Port;
            }
            Label lblIp = new Label();
            lblIp.Text = ipText;
            lblIp.Font = new Font("Segoe UI", 9.75f, FontStyle.Bold);
            lblIp.ForeColor = Theme.Text;
            lblIp.BackColor = Color.Transparent;
            lblIp.Location = new Point(20, 12);
            lblIp.Size = new Size(236, 22);
            lblIp.AutoSize = false;
            lblIp.AutoEllipsis = true;
            ToolTip tip = new ToolTip();
            if (ips.Count > 1) tip.SetToolTip(lblIp, "Все адреса компьютера:\n" + string.Join("\n", ips.ToArray()));
            info.Controls.Add(lblIp);

            lblWeb = new Label();
            lblWeb.Text = "Веб-пульт запускается…";
            lblWeb.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblWeb.ForeColor = Theme.Muted;
            lblWeb.BackColor = Color.Transparent;
            lblWeb.Location = new Point(20, 34);
            lblWeb.Size = new Size(236, 22);
            lblWeb.AutoSize = false;
            lblWeb.AutoEllipsis = true;
            webTip = new ToolTip();
            info.Controls.Add(lblWeb);

            qrPanel = new Panel();
            qrPanel.BackColor = Color.White;
            qrPanel.Location = new Point(268, 10);
            qrPanel.Size = new Size(148, 148);
            qrPanel.Resize += delegate { ApplyRounded(qrPanel, 14); };
            picQr = new PictureBox();
            picQr.BackColor = Color.White;
            picQr.Location = new Point(0, 0);
            picQr.Size = new Size(148, 148);
            picQr.SizeMode = PictureBoxSizeMode.CenterImage;
            picQr.TabStop = false;
            ToolTip qrTip = new ToolTip();
            qrTip.SetToolTip(picQr, "Наведите камеру iPhone на QR-код — Safari откроет веб-пульт и подключится автоматически.");
            qrPanel.Controls.Add(picQr);
            info.Controls.Add(qrPanel);

            info.Controls.Add(MakeLabel("1. Телефон и ПК — в одной сети Wi-Fi.", 8.5f, FontStyle.Regular, Theme.Muted, 20, 62));
            info.Controls.Add(MakeLabel("2. iPhone: наведите камеру на QR-код.", 8.5f, FontStyle.Regular, Theme.Muted, 20, 84));
            info.Controls.Add(MakeLabel("3. Android: PCDeck.apk → «Найти ПК».", 8.5f, FontStyle.Regular, Theme.Muted, 20, 106));
            info.Controls.Add(MakeLabel("4. Брандмауэр: разрешите доступ.", 8.5f, FontStyle.Regular, Theme.Muted, 20, 128));

            Label lblProgCaption = MakeLabel("ПРОГРАММЫ НА ТЕЛЕФОНЕ", 8.25f, FontStyle.Bold, Theme.Muted, 26, 452);
            Controls.Add(lblProgCaption);

            Panel progPanel = new Panel();
            progPanel.BackColor = Theme.Panel;
            progPanel.Location = new Point(24, 474);
            progPanel.Size = new Size(432, 144);
            progPanel.Resize += delegate { ApplyRounded(progPanel, 18); };
            Controls.Add(progPanel);

            emojiFont = new Font("Segoe UI Emoji", 13f);
            progNameFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            progPathFont = new Font("Segoe UI", 7.75f);

            listPrograms = new ListBox();
            listPrograms.Location = new Point(10, 8);
            listPrograms.Size = new Size(412, 76);
            listPrograms.BackColor = Theme.Panel;
            listPrograms.ForeColor = Theme.Text;
            listPrograms.BorderStyle = BorderStyle.None;
            listPrograms.DrawMode = DrawMode.OwnerDrawFixed;
            listPrograms.ItemHeight = 38;
            listPrograms.IntegralHeight = false;
            listPrograms.HorizontalScrollbar = false;
            listPrograms.TabStop = false;
            listPrograms.DrawItem += DrawProgramItem;
            listPrograms.SelectedIndexChanged += delegate { UpdateProgramButtons(); };
            progPanel.Controls.Add(listPrograms);

            lblProgramsEmpty = new Label();
            lblProgramsEmpty.Text = "Пока пусто — нажмите «Добавить программу…»";
            lblProgramsEmpty.Font = new Font("Segoe UI", 8.75f);
            lblProgramsEmpty.ForeColor = Theme.Muted;
            lblProgramsEmpty.BackColor = Color.Transparent;
            lblProgramsEmpty.AutoSize = true;
            lblProgramsEmpty.UseMnemonic = false;
            lblProgramsEmpty.Location = new Point(16, 34);
            progPanel.Controls.Add(lblProgramsEmpty);
            lblProgramsEmpty.BringToFront();

            btnAddProgram = new Button();
            btnAddProgram.Text = "+  Добавить программу…";
            btnAddProgram.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnAddProgram.ForeColor = Theme.Accent;
            btnAddProgram.BackColor = Theme.ButtonBg;
            btnAddProgram.FlatStyle = FlatStyle.Flat;
            btnAddProgram.FlatAppearance.BorderSize = 0;
            btnAddProgram.FlatAppearance.MouseOverBackColor = Theme.ButtonHover;
            btnAddProgram.FlatAppearance.MouseDownBackColor = Theme.ButtonHover;
            btnAddProgram.Location = new Point(12, 94);
            btnAddProgram.Size = new Size(218, 38);
            btnAddProgram.Cursor = Cursors.Hand;
            btnAddProgram.TabStop = false;
            btnAddProgram.Click += delegate { AddProgramsFromDialog(); };
            progPanel.Controls.Add(btnAddProgram);

            btnRemoveProgram = new Button();
            btnRemoveProgram.Text = "Удалить";
            btnRemoveProgram.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnRemoveProgram.ForeColor = Color.FromArgb(248, 113, 113);
            btnRemoveProgram.BackColor = Theme.ButtonBg;
            btnRemoveProgram.FlatStyle = FlatStyle.Flat;
            btnRemoveProgram.FlatAppearance.BorderSize = 0;
            btnRemoveProgram.FlatAppearance.MouseOverBackColor = Theme.ButtonHover;
            btnRemoveProgram.FlatAppearance.MouseDownBackColor = Theme.ButtonHover;
            btnRemoveProgram.Location = new Point(240, 94);
            btnRemoveProgram.Size = new Size(180, 38);
            btnRemoveProgram.Cursor = Cursors.Hand;
            btnRemoveProgram.TabStop = false;
            btnRemoveProgram.Enabled = false;
            btnRemoveProgram.Click += delegate { RemoveSelectedProgram(); };
            progPanel.Controls.Add(btnRemoveProgram);

            ToolTip progTip = new ToolTip();
            progTip.SetToolTip(btnAddProgram, "Выберите программу на этом компьютере — она появится кнопкой на телефоне и в веб-пульте.");
            progTip.SetToolTip(listPrograms, "Кнопки, добавленные на компьютере. На телефоне они запускают выбранные программы.");

            Label lblLogCaption = MakeLabel("ЖУРНАЛ", 8.25f, FontStyle.Bold, Theme.Muted, 26, 630);
            Controls.Add(lblLogCaption);

            Panel logPanel = new Panel();
            logPanel.BackColor = Theme.LogBg;
            logPanel.Location = new Point(24, 652);
            logPanel.Size = new Size(432, 96);
            logPanel.Padding = new Padding(12, 9, 8, 9);
            logPanel.Resize += delegate { ApplyRounded(logPanel, 14); };
            Controls.Add(logPanel);

            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.BorderStyle = BorderStyle.None;
            txtLog.BackColor = Theme.LogBg;
            txtLog.ForeColor = Theme.LogText;
            txtLog.Font = new Font("Consolas", 8.75f);
            txtLog.Dock = DockStyle.Fill;
            txtLog.TabStop = false;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.WordWrap = true;
            logPanel.Controls.Add(txtLog);

            shiftOnUpdate = new List<Control>();
            foreach (Control c in Controls)
            {
                if (c.Top >= UpdateBannerTop) shiftOnUpdate.Add(c);
            }

            btnUpdate = new Button();
            btnUpdate.Text = "";
            btnUpdate.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnUpdate.ForeColor = Theme.Accent;
            btnUpdate.BackColor = Color.FromArgb(17, 48, 40);
            btnUpdate.FlatStyle = FlatStyle.Flat;
            btnUpdate.FlatAppearance.BorderSize = 0;
            btnUpdate.FlatAppearance.MouseOverBackColor = Color.FromArgb(23, 64, 52);
            btnUpdate.FlatAppearance.MouseDownBackColor = Color.FromArgb(23, 64, 52);
            btnUpdate.Location = new Point(24, UpdateBannerTop);
            btnUpdate.Size = new Size(432, UpdateBannerHeight);
            btnUpdate.TextAlign = ContentAlignment.MiddleLeft;
            btnUpdate.Padding = new Padding(14, 0, 0, 0);
            btnUpdate.Cursor = Cursors.Hand;
            btnUpdate.TabStop = false;
            btnUpdate.Visible = false;
            btnUpdate.Resize += delegate { ApplyRounded(btnUpdate, 14); };
            btnUpdate.Click += delegate { OpenUpdateUrl(); };
            Controls.Add(btnUpdate);
            ToolTip updateTip = new ToolTip();
            updateTip.SetToolTip(btnUpdate, "Откроет страницу релиза на GitHub в браузере.");

            copyTimer = new Timer();
            copyTimer.Interval = 1500;
            copyTimer.Tick += delegate
            {
                copyTimer.Stop();
                btnCopy.Text = "Копировать";
            };

            ResumeLayout(false);
            PerformLayout();
            ApplyRounded(card, 18);
            ApplyRounded(info, 18);
            ApplyRounded(progPanel, 18);
            ApplyRounded(logPanel, 14);
            ApplyRounded(btnUpdate, 14);
            RefreshPrograms();
        }

        private void DrawProgramItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= listPrograms.Items.Count) return;
            ProgramItem item = listPrograms.Items[e.Index] as ProgramItem;
            if (item == null) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? Theme.ButtonHover : Theme.Panel;
            using (SolidBrush brush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }
            Rectangle r = e.Bounds;
            TextRenderer.DrawText(e.Graphics, item.Icon, emojiFont,
                new Rectangle(r.X + 2, r.Y + 1, 38, r.Height - 2), Theme.Text, bg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(e.Graphics, item.Name, progNameFont,
                new Rectangle(r.X + 46, r.Y + 3, r.Width - 52, 20), Theme.Text, bg,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(e.Graphics, item.Path, progPathFont,
                new Rectangle(r.X + 46, r.Y + 21, r.Width - 52, 16), Theme.Muted, bg,
                TextFormatFlags.EndEllipsis | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPadding);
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
            if (sel >= 0 && sel < listPrograms.Items.Count) listPrograms.SelectedIndex = sel;
            if (lblProgramsEmpty != null) lblProgramsEmpty.Visible = listPrograms.Items.Count == 0;
            UpdateProgramButtons();
            listPrograms.Invalidate();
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

        public void ShowUpdateBanner(string version, string url)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, string>(ShowUpdateBanner), version, url); } catch { }
                return;
            }
            if (btnUpdate == null) return;
            if (!btnUpdate.Visible)
            {
                float scale = btnUpdate.Height / (float)UpdateBannerHeight;
                int shift = (int)Math.Round(UpdateBannerShift * scale);
                ClientSize = new Size(ClientSize.Width, ClientSize.Height + shift);
                if (shiftOnUpdate != null)
                {
                    foreach (Control c in shiftOnUpdate) c.Location = new Point(c.Left, c.Top + shift);
                }
                btnUpdate.Visible = true;
                btnUpdate.BringToFront();
            }
            btnUpdate.Tag = url;
            btnUpdate.Text = "↑  Вышла новая версия " + version + " — скачать с GitHub";
        }

        private void OpenUpdateUrl()
        {
            string url = btnUpdate != null ? btnUpdate.Tag as string : null;
            if (string.IsNullOrEmpty(url)) return;
            try { Process.Start(url); }
            catch
            {
                MessageBox.Show("Не удалось открыть браузер. Ссылка на страницу релиза:\n" + url,
                    "PC Deck Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private Label MakeLabel(string text, float size, FontStyle style, Color color, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = new Font("Segoe UI", size, style);
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            l.UseMnemonic = false;
            return l;
        }

        private static void ApplyRounded(Control c, int radius)
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            float r = Math.Min(radius, Math.Min(c.Width, c.Height) / 3f);
            using (GraphicsPath path = IconFactory.RoundedRect(new RectangleF(0, 0, c.Width, c.Height), r))
            {
                Region old = c.Region;
                c.Region = new Region(path);
                if (old != null) old.Dispose();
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
            if (lblWeb == null) return;
            if (port > 0)
            {
                List<string> ips = NetInfo.GetLocalIPv4();
                string host = ips.Count > 0 ? ips[0] : "localhost";
                lblWeb.Text = "http://" + host + ":" + port + "/";
                lblWeb.ForeColor = Theme.Accent;
                if (webTip != null)
                {
                    if (ips.Count > 1)
                    {
                        List<string> urls = new List<string>();
                        foreach (string ip in ips) urls.Add("http://" + ip + ":" + port + "/");
                        webTip.SetToolTip(lblWeb, "Веб-пульт (iPhone/браузер):\n" + string.Join("\n", urls.ToArray()));
                    }
                    else
                    {
                        webTip.SetToolTip(lblWeb, "Веб-пульт (iPhone/браузер)");
                    }
                }
                ShowQr("http://" + host + ":" + port + "/#" + config.Token);
            }
            else
            {
                lblWeb.Text = "Веб-пульт выключен";
                lblWeb.ForeColor = Theme.Muted;
                ShowQr(null);
            }
        }

        private void ShowQr(string url)
        {
            if (qrPanel == null || picQr == null) return;
            if (string.IsNullOrEmpty(url))
            {
                qrPanel.Visible = false;
                return;
            }
            Bitmap bmp = QrCode.Render(url, 148);
            if (bmp == null)
            {
                qrPanel.Visible = false;
                return;
            }
            Image old = picQr.Image;
            picQr.Image = bmp;
            if (old != null) old.Dispose();
            qrPanel.Visible = true;
        }

        public void FlashCopied()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(FlashCopied)); } catch { }
                return;
            }
            btnCopy.Text = "Скопировано";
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
            lblDevices.Text = "Подключено устройств: " + count;
            lblDevices.ForeColor = count > 0 ? Theme.Accent : Theme.Text;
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
