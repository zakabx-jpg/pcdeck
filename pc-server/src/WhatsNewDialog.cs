using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PcDeck
{
    internal class WhatsNewDialog : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        private const int ClientW = 432;
        private const int CardX = 16;
        private const int CardY = 16;
        private const int CardW = 400;
        private const int BoxX = CardX + 20;
        private const int BoxY = 68;
        private const int BoxW = CardW - 40;
        private const int BoxPad = 8;
        private const int MinLines = 3;
        private const int MaxLines = 21;

        private readonly Font fTitle;
        private readonly Font fNotes;
        private readonly string titleText;
        private readonly int boxH;

        public WhatsNewDialog(string version, string body)
        {
            string ver = UpdateChecker.NormalizeTag(version ?? "");
            titleText = ver.Length > 0 ? "ЧТО НОВОГО В PC DECK " + ver : "ЧТО НОВОГО В PC DECK";

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = "PC Deck Server";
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
            fNotes = Theme.Mono(8.5f, FontStyle.Regular);

            int textW = BoxW - BoxPad * 2;
            string formatted = ReleaseNotesText.Wrap(ReleaseNotesText.Format(body), NotesColumns(textW));
            int lineCount = 1;
            for (int i = 0; i < formatted.Length; i++)
            {
                if (formatted[i] == '\n') lineCount++;
            }
            if (lineCount < MinLines) lineCount = MinLines;
            if (lineCount > MaxLines) lineCount = MaxLines;
            int lineH = (int)Math.Floor(fNotes.GetHeight(96f));
            if (lineH < 8) lineH = 8;
            int textH = lineCount * lineH + 8;
            boxH = textH + BoxPad * 2;
            int buttonY = BoxY + boxH + 22;
            int clientH = buttonY + 36 + 36;
            ClientSize = new Size(ClientW, clientH);

            TextBox txt = new TextBox();
            txt.Multiline = true;
            txt.ReadOnly = true;
            txt.BorderStyle = BorderStyle.None;
            txt.BackColor = Theme.LogBg;
            txt.ForeColor = Theme.Text;
            txt.Font = fNotes;
            txt.TabStop = false;
            txt.ScrollBars = ScrollBars.Vertical;
            txt.WordWrap = true;
            txt.Location = new Point(BoxX + BoxPad, BoxY + BoxPad);
            txt.Size = new Size(textW, textH);
            txt.Text = formatted.Replace("\r\n", "\n").Replace("\n", "\r\n");
            txt.HandleCreated += delegate
            {
                try { SetWindowTheme(txt.Handle, "DarkMode_Explorer", null); } catch { }
            };
            Controls.Add(txt);

            MonoButton ok = new MonoButton(MonoButtonKind.Accent);
            ok.Text = "ОТЛИЧНО";
            ok.Location = new Point(CardX + CardW - 20 - 180, buttonY);
            ok.Size = new Size(180, 36);
            ok.Click += delegate { Close(); };
            Controls.Add(ok);
        }

        private static int NotesColumns(int textW)
        {
            try
            {
                using (Font f = Theme.Mono(8.5f, FontStyle.Regular))
                {
                    int w = TextRenderer.MeasureText("MMMMMMMMMM", f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                    int charW = (w + 9) / 10;
                    if (charW < 1) charW = 1;
                    int cols = (textW - 22) / charW;
                    if (cols < 24) cols = 24;
                    if (cols > 96) cols = 96;
                    return cols;
                }
            }
            catch
            {
                return 44;
            }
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
                Close();
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Rectangle rect = new Rectangle(CardX, CardY, CardW, ClientSize.Height - CardY * 2);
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
            PixelIcons.Draw(g, "🚀", new RectangleF(gb.X + 6, gb.Y + 6, 14, 14), Theme.Accent);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            DrawLine(g, titleText, fTitle, Theme.Text, gb.Right + 12, gb.Y + 4);

            RectangleF box = new RectangleF(BoxX + 0.5f, BoxY + 0.5f, BoxW - 1f, boxH - 1f);
            using (GraphicsPath bp = IconFactory.ShapePath(box, 9f))
            {
                using (SolidBrush b = new SolidBrush(Theme.LogBg)) g.FillPath(b, bp);
                using (Pen p = new Pen(Theme.Line2, 1f)) g.DrawPath(p, bp);
            }
            IconFactory.Decorate(g, box, 9f, Theme.Accent, Theme.Alpha(Theme.Accent, 60));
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
                if (fNotes != null) { try { fNotes.Dispose(); } catch { } }
            }
            base.Dispose(disposing);
        }
    }
}
