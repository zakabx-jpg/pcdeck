using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PcDeck
{
    internal class UpdateApkDialog : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private const int ClientW = 432;
        private const int ClientH = 244;

        private readonly Font fTitle;
        private readonly Font fText;
        private readonly string version;

        public bool IncludeApk { get; private set; }

        public UpdateApkDialog(string version)
        {
            this.version = string.IsNullOrEmpty(version) ? "" : version;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = "PC Deck Server";
            ClientSize = new Size(ClientW, ClientH);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Mono(9f, FontStyle.Regular);
            DoubleBuffered = true;
            KeyPreview = true;
            fTitle = Theme.Mono(10f, FontStyle.Bold);
            fText = Theme.Mono(8.5f, FontStyle.Regular);

            MonoButton btnYes = new MonoButton(MonoButtonKind.Accent);
            btnYes.Text = "ДА, СКАЧАТЬ APK";
            btnYes.Location = new Point(36, 172);
            btnYes.Size = new Size(168, 36);
            btnYes.Click += delegate { Finish(true); };
            Controls.Add(btnYes);

            MonoButton btnNo = new MonoButton(MonoButtonKind.Neutral);
            btnNo.Text = "НЕТ, ТОЛЬКО СЕРВЕР";
            btnNo.Location = new Point(216, 172);
            btnNo.Size = new Size(180, 36);
            btnNo.Click += delegate { Finish(false); };
            Controls.Add(btnNo);
        }

        private void Finish(bool includeApk)
        {
            IncludeApk = includeApk;
            DialogResult = DialogResult.OK;
            Close();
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

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Rectangle rect = new Rectangle(16, 16, 400, 212);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = IconFactory.ShapePath(new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), 18f))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
                Region oldClip = g.Clip;
                g.SetClip(path, CombineMode.Intersect);
                Rectangle glowRect = new Rectangle(rect.X, rect.Y, rect.Width, 96);
                using (LinearGradientBrush lg = new LinearGradientBrush(glowRect, Theme.Alpha(Theme.Accent, 16), Theme.Alpha(Theme.Accent, 0), LinearGradientMode.Vertical))
                {
                    g.FillRectangle(lg, glowRect);
                }
                g.Clip = oldClip;
                using (Pen p = new Pen(Theme.Line, 1f)) g.DrawPath(p, path);
            }
            IconFactory.Decorate(g, new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), 18f, Theme.Accent, Theme.Alpha(Theme.Accent, 70));
            RectangleF gb = new RectangleF(rect.X + 20, rect.Y + 20, 26, 26);
            using (GraphicsPath gp = IconFactory.ShapePath(gb, 8f))
            {
                using (SolidBrush b = new SolidBrush(Theme.Alpha(Theme.Accent, 28))) g.FillPath(b, gp);
                using (Pen p = new Pen(Theme.Alpha(Theme.Accent, 120), 1f)) g.DrawPath(p, gp);
            }
            PixelIcons.Draw(g, "↑", new RectangleF(gb.X + 6, gb.Y + 6, 14, 14), Theme.Accent);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            DrawLine(g, "НУЖЕН APK ДЛЯ ANDROID?", fTitle, Theme.Text, gb.Right + 12, gb.Y + 4);
            string[] lines = new string[]
            {
                version.Length > 0
                    ? "Обновление сервера " + version + " установится автоматически."
                    : "Обновление сервера установится автоматически.",
                "PCDeck.apk нужен только для приложения на Android —",
                "он сохранится рядом с программой.",
                "Для iPhone и веб-пульта в браузере APK не нужен."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                DrawLine(g, lines[i], fText, Theme.Mix(Theme.Text2, Theme.Text, 0.35f), rect.X + 20, rect.Y + 58 + i * 20);
            }
        }

        private static void DrawLine(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(text, font, b, x, y, sf);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (fTitle != null) { try { fTitle.Dispose(); } catch { } }
                if (fText != null) { try { fText.Dispose(); } catch { } }
            }
            base.Dispose(disposing);
        }
    }
}
