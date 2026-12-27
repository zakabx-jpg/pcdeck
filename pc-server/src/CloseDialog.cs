using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PcDeck
{
    internal class PixelCheck : Control
    {
        private bool hover;
        private bool isChecked;

        public event EventHandler CheckedChanged;

        public PixelCheck()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = Theme.Mono(8.5f, FontStyle.Regular);
            BackColor = Theme.Card;
            ForeColor = Theme.Text2;
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                EventHandler h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            Checked = !Checked;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF box = new RectangleF(1f, (Height - 16) / 2f, 16f, 16f);
            using (GraphicsPath path = IconFactory.ShapePath(box, 4.5f))
            {
                Color fill = isChecked ? Theme.Alpha(Theme.Accent, 36)
                    : hover ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(8, 255, 255, 255);
                Color border = isChecked ? Theme.Accent
                    : hover || Focused ? Theme.Alpha(Theme.Accent, 170) : Theme.Line2;
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = new Pen(border, 1f)) g.DrawPath(p, path);
            }
            if (isChecked)
            {
                PixelIcons.Draw(g, "✓", new RectangleF(box.X + 2, box.Y + 2, 12, 12), Theme.Accent);
            }
            g.SmoothingMode = SmoothingMode.Default;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(isChecked || hover ? Theme.Text : Theme.Mix(Theme.Text2, Theme.Text, 0.3f)))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(Text, Font, tb, new RectangleF(26f, 0f, Width - 26f, Height), sf);
            }
        }
    }

    internal class CloseChoiceDialog : Form
    {
        public const int ChoiceCancel = 0;
        public const int ChoiceTray = 1;
        public const int ChoiceExit = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private const int ClientW = 432;
        private const int ClientH = 244;

        private readonly Font fTitle;
        private readonly Font fText;
        private PixelCheck chkRemember;

        public int Choice { get; private set; }

        public bool Remember
        {
            get { return chkRemember != null && chkRemember.Checked; }
        }

        public CloseChoiceDialog()
        {
            Choice = ChoiceCancel;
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

            chkRemember = new PixelCheck();
            chkRemember.Text = "Запомнить выбор";
            chkRemember.Location = new Point(36, 136);
            chkRemember.Size = new Size(220, 26);
            Controls.Add(chkRemember);

            MonoButton btnTray = new MonoButton(MonoButtonKind.Accent);
            btnTray.Text = "СВЕРНУТЬ В ТРЕЙ";
            btnTray.Location = new Point(36, 172);
            btnTray.Size = new Size(168, 36);
            btnTray.Click += delegate { Finish(ChoiceTray); };
            Controls.Add(btnTray);

            MonoButton btnExit = new MonoButton(MonoButtonKind.Danger);
            btnExit.Text = "ЗАКРЫТЬ ПРОГРАММУ";
            btnExit.Location = new Point(216, 172);
            btnExit.Size = new Size(180, 36);
            btnExit.Click += delegate { Finish(ChoiceExit); };
            Controls.Add(btnExit);
        }

        private void Finish(int choice)
        {
            Choice = choice;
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
                Choice = ChoiceCancel;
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
            PixelIcons.Draw(g, "×", new RectangleF(gb.X + 6, gb.Y + 6, 14, 14), Theme.Accent);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            DrawLine(g, "ЗАКРЫТЬ PC DECK?", fTitle, Theme.Text, gb.Right + 12, gb.Y + 4);
            string[] lines = new string[]
            {
                "Свернуть в трей — окно скроется, сервер продолжит",
                "работать: телефон и веб-пульт останутся онлайн.",
                "Закрыть программу — сервер остановится полностью."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                DrawLine(g, lines[i], fText, Theme.Mix(Theme.Text2, Theme.Text, 0.35f), rect.X + 20, rect.Y + 64 + i * 20);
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
