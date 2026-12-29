using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PcDeck
{
    internal class ToggleSwitch : Control
    {
        private bool isChecked;
        private bool hover;
        private float knobPos;
        private float animTarget;
        private Timer anim;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Size = new Size(46, 24);
            BackColor = Theme.Card;
            anim = new Timer();
            anim.Interval = 15;
            anim.Tick += delegate
            {
                float diff = animTarget - knobPos;
                if (Math.Abs(diff) <= 0.12f)
                {
                    knobPos = animTarget;
                    anim.Stop();
                }
                else
                {
                    knobPos += diff * 0.35f;
                }
                Invalidate();
            };
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                animTarget = value ? 1f : 0f;
                if (IsHandleCreated) anim.Start(); else knobPos = animTarget;
                Invalidate();
                EventHandler h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public void SetCheckedSilent(bool value)
        {
            isChecked = value;
            animTarget = value ? 1f : 0f;
            knobPos = animTarget;
            if (anim != null) anim.Stop();
            Invalidate();
        }

        public void RefreshTheme()
        {
            BackColor = Theme.Card;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Space || keyData == Keys.Enter) return true;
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
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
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
            RectangleF track = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = IconFactory.RoundedRect(track, track.Height / 2f))
            {
                Color fill = isChecked ? Theme.Accent
                    : hover || Focused ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(9, 255, 255, 255);
                Color border = isChecked ? Theme.Accent
                    : hover || Focused ? Theme.Alpha(Theme.Accent, 170) : Theme.Line2;
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen p = new Pen(border, 1f)) g.DrawPath(p, path);
            }
            float pad = 4f;
            float d = Height - pad * 2f;
            float x0 = pad;
            float x1 = Width - pad - d;
            float kx = x0 + (x1 - x0) * knobPos;
            using (SolidBrush kb = new SolidBrush(isChecked ? Theme.Bright : Theme.Text2))
            {
                g.FillEllipse(kb, kx, pad, d, d);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (anim != null) { try { anim.Stop(); anim.Dispose(); } catch { } anim = null; }
            }
            base.Dispose(disposing);
        }
    }

    internal class ThemePicker : Control
    {
        private const float Gap = 8f;
        private readonly List<Font> ownedFonts = new List<Font>();
        private Font fName;
        private string selectedId = Themes.DefaultId;
        private int hoverIndex = -1;
        private int focusIndex;

        public event Action<string> ThemeClicked;

        public ThemePicker()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
            Size = new Size(408, 80);
            BuildFonts();
        }

        public string SelectedId
        {
            get { return selectedId; }
            set
            {
                string norm = Themes.Normalize(value).Id;
                if (selectedId == norm) return;
                selectedId = norm;
                for (int i = 0; i < Themes.All.Length; i++)
                {
                    if (Themes.All[i].Id == norm) { focusIndex = i; break; }
                }
                Invalidate();
            }
        }

        public void RefreshTheme()
        {
            Font[] old = ownedFonts.ToArray();
            ownedFonts.Clear();
            BuildFonts();
            BackColor = Theme.Card;
            foreach (Font f in old) { try { f.Dispose(); } catch { } }
            Invalidate();
        }

        private void BuildFonts()
        {
            fName = Theme.Mono(7.75f, FontStyle.Bold);
            ownedFonts.Add(fName);
        }

        private int IndexAt(int x)
        {
            int n = Themes.All.Length;
            float tileW = (Width - Gap * (n - 1)) / n;
            if (tileW <= 0f || x < 0 || x > Width) return -1;
            int idx = (int)(x / (tileW + Gap));
            if (idx < 0 || idx >= n) return -1;
            float left = idx * (tileW + Gap);
            if (x > left + tileW) return -1;
            return idx;
        }

        private void ChooseIndex(int idx)
        {
            if (idx < 0 || idx >= Themes.All.Length) return;
            focusIndex = idx;
            Action<string> h = ThemeClicked;
            if (h != null) h(Themes.All[idx].Id);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Space || keyData == Keys.Enter) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = IndexAt(e.X);
            if (idx != hoverIndex)
            {
                hoverIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1)
            {
                hoverIndex = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            ChooseIndex(IndexAt(e.X));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int n = Themes.All.Length;
            if (e.KeyCode == Keys.Left)
            {
                int next = focusIndex - 1;
                if (next < 0) next = n - 1;
                ChooseIndex(next);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                int next = focusIndex + 1;
                if (next >= n) next = 0;
                ChooseIndex(next);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                ChooseIndex(focusIndex);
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
            int n = Themes.All.Length;
            float tileW = (Width - Gap * (n - 1)) / n;
            float tileH = Height;
            for (int i = 0; i < n; i++)
            {
                ThemePalette p = Themes.All[i];
                RectangleF r = new RectangleF(i * (tileW + Gap) + 0.5f, 0.5f, tileW - 1f, tileH - 1f);
                bool selected = p.Id == selectedId;
                bool hov = i == hoverIndex;
                using (GraphicsPath path = IconFactory.ShapePath(r, 12f))
                {
                    Color fill = selected ? Theme.Alpha(Theme.Accent, 30)
                        : hov ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(8, 255, 255, 255);
                    Color border = selected ? Theme.Accent
                        : hov ? Theme.Alpha(Theme.Accent, 160) : Theme.Line2;
                    using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                    using (Pen pen = new Pen(border, selected ? 1.4f : 1f)) g.DrawPath(pen, path);
                }
                IconFactory.Decorate(g, r, 12f, selected ? Theme.Accent : Theme.Alpha(Theme.Accent, 90), Theme.Alpha(Theme.Accent, 70));
                if (selected)
                {
                    PixelIcons.Draw(g, "✓", new RectangleF(r.Right - 17f, r.Y + 6f, 9f, 9f), Theme.Accent);
                }
                RectangleF sw = new RectangleF(r.X + (r.Width - 24f) / 2f, r.Y + 13f, 24f, 24f);
                using (GraphicsPath sp = IconFactory.RoundedRect(sw, 7f))
                {
                    using (SolidBrush sb = new SolidBrush(p.Bg)) g.FillPath(sb, sp);
                    using (Pen spen = new Pen(p.Accent, 1.4f)) g.DrawPath(spen, sp);
                }
                using (GraphicsPath dot = IconFactory.RoundedRect(new RectangleF(sw.X + 7f, sw.Y + 7f, 10f, 10f), 3f))
                {
                    using (SolidBrush db = new SolidBrush(p.Accent)) g.FillPath(db, dot);
                }
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (SolidBrush tb = new SolidBrush(selected ? Theme.Accent : hov ? Theme.Text : Theme.Text2))
                using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags |= StringFormatFlags.NoWrap;
                    g.DrawString(p.Name, fName, tb, new RectangleF(r.X, r.Y + 44f, r.Width, 24f), sf);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (Font f in ownedFonts) { try { f.Dispose(); } catch { } }
                ownedFonts.Clear();
            }
            base.Dispose(disposing);
        }
    }

    internal class SettingsDialog : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private const int ClientW = 480;
        private const int ClientH = 468;

        private readonly Func<bool, bool> setAutostart;
        private readonly Func<string, bool> applyTheme;
        private readonly Action<string> log;
        private readonly List<Font> ownedFonts = new List<Font>();

        private Font fTitle;
        private Font fName;
        private Font fDesc;
        private Font fCaption;
        private Font fHint;

        private ToggleSwitch toggle;
        private ThemePicker picker;
        private MonoButton btnDone;

        private string currentThemeId;
        private bool autostartEnabled;
        private bool autostartError;
        private bool syncingAutostart;

        public SettingsDialog(string themeId, bool runWithWindows,
            Func<bool, bool> setAutostartCallback,
            Func<string, bool> applyThemeCallback,
            Action<string> logCallback)
        {
            setAutostart = setAutostartCallback;
            applyTheme = applyThemeCallback;
            log = logCallback;
            currentThemeId = Themes.Normalize(themeId).Id;
            autostartEnabled = runWithWindows;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = "PC Deck Server — Настройки";
            ClientSize = new Size(ClientW, ClientH);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Own(Theme.Mono(9f, FontStyle.Regular));
            DoubleBuffered = true;
            KeyPreview = true;
            BuildFonts();

            toggle = new ToggleSwitch();
            toggle.Location = new Point(382, 118);
            toggle.Size = new Size(46, 24);
            toggle.SetCheckedSilent(autostartEnabled);
            toggle.CheckedChanged += OnAutostartChanged;
            Controls.Add(toggle);

            picker = new ThemePicker();
            picker.Location = new Point(36, 250);
            picker.Size = new Size(408, 80);
            picker.SelectedId = currentThemeId;
            picker.ThemeClicked += OnThemeClicked;
            Controls.Add(picker);

            btnDone = new MonoButton(MonoButtonKind.Accent);
            btnDone.Text = "ГОТОВО";
            btnDone.Location = new Point(296, 396);
            btnDone.Size = new Size(148, 36);
            btnDone.Click += delegate
            {
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnDone);
        }

        public void SyncTheme(string id)
        {
            if (IsDisposed) return;
            string norm = Themes.Normalize(id).Id;
            bool changed = !string.Equals(norm, currentThemeId, StringComparison.Ordinal);
            currentThemeId = norm;
            bool pickerChanged = false;
            if (picker != null && !string.Equals(picker.SelectedId, norm, StringComparison.Ordinal))
            {
                picker.SelectedId = norm;
                pickerChanged = true;
            }
            if (changed || pickerChanged) RefreshTheme();
        }

        private Font Own(Font f)
        {
            ownedFonts.Add(f);
            return f;
        }

        private void BuildFonts()
        {
            fTitle = Own(Theme.Mono(10f, FontStyle.Bold));
            fName = Own(Theme.Mono(9.75f, FontStyle.Bold));
            fDesc = Own(Theme.Mono(8.25f, FontStyle.Regular));
            fCaption = Own(Theme.Mono(8.25f, FontStyle.Bold));
            fHint = Own(Theme.Mono(8.25f, FontStyle.Regular));
        }

        private void RefreshTheme()
        {
            if (IsDisposed) return;
            Font[] old = ownedFonts.ToArray();
            ownedFonts.Clear();
            Font = Own(Theme.Mono(9f, FontStyle.Regular));
            BuildFonts();
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            if (toggle != null) toggle.RefreshTheme();
            if (picker != null) picker.RefreshTheme();
            if (btnDone != null) btnDone.RefreshTheme();
            foreach (Font f in old) { try { f.Dispose(); } catch { } }
            Invalidate(true);
        }

        private void OnThemeClicked(string id)
        {
            if (IsDisposed) return;
            if (applyTheme != null)
            {
                bool ok = false;
                try { ok = applyTheme(id); } catch { ok = false; }
                if (!ok) return;
            }
            string norm = Themes.Normalize(id).Id;
            currentThemeId = norm;
            if (picker != null) picker.SelectedId = norm;
            RefreshTheme();
        }

        private void OnAutostartChanged(object sender, EventArgs e)
        {
            if (syncingAutostart || toggle == null) return;
            bool want = toggle.Checked;
            bool ok = false;
            try { ok = setAutostart != null && setAutostart(want); } catch { ok = false; }
            if (!ok)
            {
                syncingAutostart = true;
                toggle.SetCheckedSilent(!want);
                syncingAutostart = false;
                autostartEnabled = !want;
                autostartError = true;
                Invalidate();
                return;
            }
            autostartEnabled = want;
            autostartError = false;
            if (log != null)
            {
                try { log(want ? "Запуск с Windows включён" : "Запуск с Windows выключен"); } catch { }
            }
            Invalidate();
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
            Rectangle rect = new Rectangle(16, 16, Math.Max(200, ClientSize.Width - 32), Math.Max(200, ClientSize.Height - 32));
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
            RectangleF gb = new RectangleF(rect.X + 20, rect.Y + 18, 26, 26);
            using (GraphicsPath gp = IconFactory.ShapePath(gb, 8f))
            {
                using (SolidBrush b = new SolidBrush(Theme.Alpha(Theme.Accent, 28))) g.FillPath(b, gp);
                using (Pen p = new Pen(Theme.Alpha(Theme.Accent, 120), 1f)) g.DrawPath(p, gp);
            }
            PixelIcons.Draw(g, "⚙", new RectangleF(gb.X + 6, gb.Y + 6, 14, 14), Theme.Accent);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            DrawLine(g, "НАСТРОЙКИ", fTitle, Theme.Text, gb.Right + 12, gb.Y + 4);

            Color caption = Theme.Mix(Theme.Muted, Theme.Text2, 0.6f);
            Color body = Theme.Mix(Theme.Text2, Theme.Text, 0.35f);
            using (Pen dp = new Pen(Theme.Alpha(Theme.Text2, 34), 1f))
            {
                dp.Alignment = PenAlignment.Center;
                g.DrawLine(dp, rect.X + 20, 78.5f, rect.Right - 20, 78.5f);
                g.DrawLine(dp, rect.X + 20, 210.5f, rect.Right - 20, 210.5f);
            }

            float x = rect.X + 20f;
            DrawTracked(g, "ЗАПУСК С WINDOWS", fCaption, caption, x, 92f, 1.6f);
            DrawLine(g, "Запуск с Windows", fName, Theme.Text, x, 119f);
            DrawLine(g, "PC Deck будет запускаться вместе с Windows", fDesc, body, x, 145f);
            DrawLine(g, "и работать в трее. Телефон останется на связи.", fDesc, body, x, 163f);

            Color statusColor;
            Color statusTextColor;
            string statusText;
            if (autostartError)
            {
                statusColor = Theme.Danger;
                statusTextColor = Theme.Danger;
                statusText = "Не удалось изменить автозапуск. Попробуйте ещё раз.";
            }
            else if (autostartEnabled)
            {
                statusColor = Theme.Lime;
                statusTextColor = Theme.Lime;
                statusText = "Включено — PC Deck запускается при входе в Windows";
            }
            else
            {
                statusColor = Theme.Muted;
                statusTextColor = body;
                statusText = "Выключено — PC Deck не запускается вместе с Windows";
            }
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush dot = new SolidBrush(statusColor))
            {
                g.FillEllipse(dot, x, 189f, 6f, 6f);
            }
            g.SmoothingMode = old;
            DrawLine(g, FitText(g, statusText, fHint, rect.Width - 52f), fHint, statusTextColor, x + 12f, 183f);

            DrawTracked(g, "ТЕМА ОФОРМЛЕНИЯ", fCaption, caption, x, 224f, 1.6f);
            DrawLine(g, FitText(g, "Тема применяется сразу — на ПК, телефоне и в веб-пульте.", fHint, rect.Width - 40f), fHint, body, x, 342f);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (Font f in ownedFonts) { try { f.Dispose(); } catch { } }
                ownedFonts.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
