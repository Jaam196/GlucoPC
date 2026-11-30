using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlucoPC
{
    /// <summary>Colours, fonts and background of the current theme (all customisable).</summary>
    static class Theme
    {
        public static Color Bg, Side, Card, Border, Input, Fg, Dim, Accent, AccentDark;
        public static int CardAlpha = 255;
        public static readonly Color Danger = Color.FromArgb(239, 83, 80);
        public static readonly Color Ok = Color.FromArgb(46, 204, 113);
        public static readonly Color Warn = Color.FromArgb(241, 196, 15);
        public static bool IsDark { get { return Bg.GetBrightness() < 0.5f; } }

        public static float D { get { return OverlayForm.Dpi; } }
        public static int S(float v) { return (int)Math.Round(v * D); }

        public const string IconFont = "Segoe MDL2 Assets";
        public static string UiFont = "Segoe UI";
        public static float FontScale = 1f;
        public static Font Base, Small, Bold, Section, Title;
        public static Font Icon(float size) { return new Font(IconFont, size); }
        public static Font F(float size, FontStyle st)
        {
            try { return new Font(UiFont, size * FontScale, st); }
            catch { return new Font("Segoe UI", size * FontScale, st); }
        }
        public static Font Semi(float size)
        {
            if (UiFont == "Segoe UI") return new Font("Segoe UI Semibold", size * FontScale);
            return F(size, FontStyle.Bold);
        }

        // ---- background image
        static Image bgImage;
        static string bgPath;
        public static int BgDim = 60;
        public static string BgMode = "cover";
        public static Image BgImage { get { return bgImage; } }

        // Bg, Side, Card, Border, Input, Fg, Dim, Accent
        public static readonly string[] PresetNames = { "Oscuro", "Medianoche", "Grafito", "Océano", "Bosque", "Morado", "Rosa", "Claro", "Arena", "Alto contraste" };
        static readonly int[][] Presets = {
            new[] { 0x111317, 0x0C0E11, 0x1B1E24, 0x2C313A, 0x242830, 0xECEFF4, 0x969EAC, 0x4F8CFF },
            new[] { 0x0D111C, 0x090C14, 0x161C2C, 0x262E44, 0x1E2538, 0xE6ECF8, 0x8C98B2, 0x6366F1 },
            new[] { 0x181818, 0x121212, 0x242424, 0x363636, 0x2E2E2E, 0xF0F0F0, 0xA0A0A0, 0xFF9F0A },
            new[] { 0x0A1920, 0x071218, 0x102630, 0x1E3E4C, 0x16323E, 0xE1F5FA, 0x82AAB6, 0x00BCD4 },
            new[] { 0x0E1611, 0x0A100C, 0x16231B, 0x24382B, 0x1E2E24, 0xE6F2EA, 0x8CA696, 0x2ECC71 },
            new[] { 0x140E1E, 0x0E0A16, 0x201830, 0x34284C, 0x2A203E, 0xF0EAFA, 0xA596BE, 0xA855F7 },
            new[] { 0x1C0E16, 0x140A10, 0x2A1622, 0x442636, 0x361E2C, 0xFAEAF2, 0xBE96AA, 0xEC4899 },
            new[] { 0xF3F5F8, 0xFFFFFF, 0xFFFFFF, 0xDEE2E8, 0xF0F2F5, 0x181C24, 0x646E7D, 0x2563EB },
            new[] { 0xF5F0E8, 0xFBF8F2, 0xFFFDF8, 0xE4DCCD, 0xF1EBE0, 0x2B2419, 0x7C705E, 0xD97706 },
            new[] { 0x000000, 0x000000, 0x0C0C0C, 0x5A5A5A, 0x181818, 0xFFFFFF, 0xD0D0D0, 0xFFD600 } };

        public static void LoadPreset(AppSettings s, int i)
        {
            i = Math.Max(0, Math.Min(Presets.Length - 1, i));
            var p = Presets[i];
            Func<int, int> c = v => unchecked((int)0xFF000000) | v;
            s.UiTheme = PresetNames[i];
            s.UiBg = c(p[0]); s.UiSide = c(p[1]); s.UiCard = c(p[2]); s.UiBorder = c(p[3]);
            s.UiInput = c(p[4]); s.UiText = c(p[5]); s.UiDim = c(p[6]); s.UiAccent = c(p[7]);
        }

        public static void Apply(AppSettings s)
        {
            Bg = Color.FromArgb(s.UiBg); Side = Color.FromArgb(s.UiSide); Card = Color.FromArgb(s.UiCard);
            Border = Color.FromArgb(s.UiBorder); Input = Color.FromArgb(s.UiInput); Fg = Color.FromArgb(s.UiText);
            Dim = Color.FromArgb(s.UiDim); Accent = Color.FromArgb(s.UiAccent);
            AccentDark = Mix(Accent, Color.Black, 0.18f);
            CardAlpha = Math.Max(30, Math.Min(255, s.UiCardAlpha * 255 / 100));
            UiFont = string.IsNullOrEmpty(s.UiFont) ? "Segoe UI" : s.UiFont;
            FontScale = Math.Max(0.8f, Math.Min(1.4f, s.UiFontScale / 100f));
            Base = F(9.75f, FontStyle.Regular);
            Small = F(8.5f, FontStyle.Regular);
            Bold = Semi(9.75f);
            Section = Semi(11f);
            Title = Semi(18f);
            BgDim = s.UiBgDim;
            BgMode = s.UiBgMode ?? "cover";
            if (bgPath != s.UiBgImage)
            {
                bgPath = s.UiBgImage;
                if (bgImage != null) { bgImage.Dispose(); bgImage = null; }
                try { if (!string.IsNullOrEmpty(bgPath) && File.Exists(bgPath)) bgImage = LoadImage(bgPath); }
                catch (Exception ex) { Log.E("Fondo: " + ex.Message); }
            }
            Anim.Enabled = s.UiAnimations;
            Anim.Speed = Math.Max(0.25, s.UiAnimSpeed / 100.0);
            Gl.Use24 = s.OvClock24;
        }

        /// <summary>Loads an image without keeping the file locked.</summary>
        public static Image LoadImage(string path)
        {
            using (var ms = new MemoryStream(File.ReadAllBytes(path)))
            using (var img = Image.FromStream(ms))
                return new Bitmap(img);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static Color CardFill { get { return Color.FromArgb(CardAlpha, Card); } }
        public static Color OnAccent { get { return Accent.GetBrightness() > 0.72f ? Color.Black : Color.White; } }

        /// <summary>Paints the page background (colour + optional image + dim layer).</summary>
        public static void PaintBackground(Graphics g, Rectangle r)
        {
            using (var b = new SolidBrush(Bg)) g.FillRectangle(b, r);
            if (bgImage == null || r.Width <= 0 || r.Height <= 0) return;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            if (BgMode == "tile")
                using (var tb = new TextureBrush(bgImage)) g.FillRectangle(tb, r);
            else if (BgMode == "stretch")
                g.DrawImage(bgImage, r);
            else
            {
                float iw = bgImage.Width, ih = bgImage.Height;
                float sc = BgMode == "fit" ? Math.Min(r.Width / iw, r.Height / ih) : BgMode == "center" ? 1f : Math.Max(r.Width / iw, r.Height / ih);
                float w = iw * sc, h = ih * sc;
                g.DrawImage(bgImage, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
            }
            if (BgDim > 0)
                using (var b = new SolidBrush(Color.FromArgb(BgDim * 255 / 100, Bg))) g.FillRectangle(b, r);
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d < 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);
        public static void DarkScroll(Control c) { try { SetWindowTheme(c.Handle, IsDark ? "DarkMode_Explorer" : "Explorer", null); } catch { } }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
        /// <summary>Title bar matching the theme (Windows 10 2004+/11).</summary>
        public static void DarkTitle(Form f)
        {
            try
            {
                int on = IsDark ? 1 : 0;
                DwmSetWindowAttribute(f.Handle, 20, ref on, 4);
                int color = Side.R | (Side.G << 8) | (Side.B << 16);
                DwmSetWindowAttribute(f.Handle, 35, ref color, 4);
                int text = Fg.R | (Fg.G << 8) | (Fg.B << 16);
                DwmSetWindowAttribute(f.Handle, 36, ref text, 4);
            }
            catch { }
        }
    }

    /// <summary>Tiny animation engine (ease-out), respects the "animations" setting.</summary>
    static class Anim
    {
        public static bool Enabled = true;
        public static double Speed = 1;
        class Job { public DateTime Start; public double Ms; public Action<double> Step; public Action Done; public object Key; }
        static readonly List<Job> jobs = new List<Job>();
        static Timer timer;

        public static double Ease(double t) { return 1 - Math.Pow(1 - t, 3); }

        /// <summary>Runs step(0..1) over ms. A new animation with the same key replaces the old one.</summary>
        public static void Run(object key, double ms, Action<double> step, Action done)
        {
            if (key != null) jobs.RemoveAll(j => Equals(j.Key, key));
            if (!Enabled || ms <= 0)
            {
                step(1);
                if (done != null) done();
                return;
            }
            jobs.Add(new Job { Start = DateTime.Now, Ms = ms / Speed, Step = step, Done = done, Key = key });
            if (timer == null)
            {
                timer = new Timer { Interval = 15 };
                timer.Tick += Tick;
            }
            timer.Start();
        }

        static void Tick(object sender, EventArgs e)
        {
            var now = DateTime.Now;
            foreach (var j in jobs.ToArray())
            {
                double p = Math.Min(1, (now - j.Start).TotalMilliseconds / j.Ms);
                try { j.Step(Ease(p)); } catch { }
                if (p >= 1)
                {
                    jobs.Remove(j);
                    try { if (j.Done != null) j.Done(); } catch { }
                }
            }
            if (jobs.Count == 0) timer.Stop();
        }

        public static void FadeIn(Form f)
        {
            if (!Enabled) return;
            f.Opacity = 0;
            f.Shown += delegate { Run(f, 220, p => { if (!f.IsDisposed) f.Opacity = p; }, null); };
        }
    }

    /// <summary>Base for owner-drawn controls, with animated hover (0..1).</summary>
    class Owner : Control
    {
        protected bool hover;
        protected float hv;
        public Owner()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            ForeColor = Theme.Fg;
            Font = Theme.Base;
        }
        void HoverTo(float target)
        {
            float start = hv;
            Anim.Run(this, 160, p => { hv = start + (target - start) * (float)p; if (!IsDisposed) Invalidate(); }, null);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; HoverTo(1); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; HoverTo(0); base.OnMouseLeave(e); }
    }

    /// <summary>On/off switch with sliding knob.</summary>
    class Toggle : Owner
    {
        bool on;
        float pos;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                float start = pos, target = on ? 1 : 0;
                Anim.Run("tg" + GetHashCode(), 180, p => { pos = start + (target - start) * (float)p; if (!IsDisposed) Invalidate(); }, null);
                var h = CheckedChanged; if (h != null) h(this, EventArgs.Empty);
            }
        }
        public Toggle(bool val)
        {
            on = val; pos = val ? 1 : 0;
            Size = new Size(Theme.S(46), Theme.S(24));
            Cursor = Cursors.Hand;
            Anchor = AnchorStyles.Right;
        }
        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            Color off = Theme.Mix(Theme.Border, Theme.Fg, 0.12f + hv * 0.1f);
            Color onc = Theme.Mix(Theme.Accent, Theme.AccentDark, hv);
            using (var p = Theme.Round(r, r.Height / 2))
            using (var b = new SolidBrush(Theme.Mix(off, onc, pos))) g.FillPath(b, p);
            float k = r.Height - Theme.S(8);
            float x = r.X + Theme.S(4) + (r.Width - k - Theme.S(8)) * pos;
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, r.Y + Theme.S(4), k, k);
        }
    }

    /// <summary>Flat slider with value text.</summary>
    class Slider : Owner
    {
        int min, max, val;
        readonly string suffix;
        bool drag;
        public event EventHandler ValueChanged;
        public event EventHandler Released;
        public int Value
        {
            get { return val; }
            set
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v == val) return;
                val = v; Invalidate();
                var h = ValueChanged; if (h != null) h(this, EventArgs.Empty);
            }
        }
        public Slider(int min, int max, int val, string suffix)
        {
            this.min = min; this.max = max; this.val = Math.Max(min, Math.Min(max, val)); this.suffix = suffix;
            Size = new Size(Theme.S(300), Theme.S(28));
            Cursor = Cursors.Hand;
            Anchor = AnchorStyles.Right;
        }
        float TrackW { get { return Width - Theme.S(64); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float pad = Theme.S(9), cy = Height / 2f, tw = TrackW - pad * 2;
            float frac = max > min ? (val - min) / (float)(max - min) : 0;
            using (var p = Theme.Round(new RectangleF(pad, cy - Theme.S(2), tw, Theme.S(4)), Theme.S(2)))
            using (var b = new SolidBrush(Theme.Mix(Theme.Border, Theme.Fg, 0.1f))) g.FillPath(b, p);
            using (var p = Theme.Round(new RectangleF(pad, cy - Theme.S(2), Math.Max(1, tw * frac), Theme.S(4)), Theme.S(2)))
            using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
            float kr = Theme.S(8) + Theme.S(2) * (drag ? 1 : hv);
            float kx = pad + tw * frac;
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, kx - kr, cy - kr, kr * 2, kr * 2);
            using (var pen = new Pen(Theme.Mix(Theme.Border, Color.Black, 0.2f))) g.DrawEllipse(pen, kx - kr, cy - kr, kr * 2, kr * 2);
            using (var b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, kx - kr / 2.2f, cy - kr / 2.2f, kr / 1.1f, kr / 1.1f);
            TextRenderer.DrawText(g, val + suffix, Theme.Base, new Rectangle((int)TrackW, 0, Width - (int)TrackW, Height), Theme.Fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
        }
        void SetFromX(int x)
        {
            float pad = Theme.S(9), tw = TrackW - pad * 2;
            float f = Math.Max(0, Math.Min(1, (x - pad) / tw));
            Value = (int)Math.Round(min + f * (max - min));
        }
        protected override void OnMouseDown(MouseEventArgs e) { drag = true; SetFromX(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) SetFromX(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            drag = false; Invalidate(); base.OnMouseUp(e);
            var h = Released; if (h != null) h(this, EventArgs.Empty);
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Value += e.Delta > 0 ? 1 : -1; base.OnMouseWheel(e);
            var h = Released; if (h != null) h(this, EventArgs.Empty);
        }
    }

    /// <summary>Rounded button (primary = accent).</summary>
    class FlatBtn : Owner
    {
        readonly bool primary;
        readonly string icon;
        public FlatBtn(string text, bool primary, EventHandler click) : this(text, primary, null, click) { }
        public FlatBtn(string text, bool primary, string icon, EventHandler click)
        {
            Text = text; this.primary = primary; this.icon = icon;
            Font = Theme.Bold;
            Cursor = Cursors.Hand;
            var sz = TextRenderer.MeasureText(text, Font);
            Size = new Size(sz.Width + Theme.S(icon != null ? 52 : 32), Math.Max(Theme.S(34), sz.Height + Theme.S(14)));
            Margin = new Padding(0, Theme.S(4), Theme.S(8), Theme.S(4));
            if (click != null) Click += click;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = primary ? Theme.Mix(Theme.Accent, Theme.AccentDark, hv) : Theme.Mix(Theme.Input, Theme.Mix(Theme.Input, Theme.Fg, 0.12f), hv);
            if (!Enabled) bg = Theme.Mix(Theme.Input, Theme.Bg, 0.5f);
            Color fg = primary ? Theme.OnAccent : Theme.Fg;
            if (!Enabled) fg = Theme.Dim;
            using (var p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Theme.S(6)))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                if (!primary) using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
            int x = Theme.S(16);
            if (icon != null)
            {
                using (var f = Theme.Icon(10f))
                    TextRenderer.DrawText(g, icon, f, new Rectangle(Theme.S(12), 0, Theme.S(20), Height), fg, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                x = Theme.S(36);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x - Theme.S(8), Height), fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    /// <summary>Text box with rounded border and optional "show password" eye.</summary>
    class InputBox : Panel
    {
        public readonly TextBox Box;
        bool focused;
        public InputBox(string text, bool password)
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
            Size = new Size(Theme.S(320), Math.Max(Theme.S(34), Theme.Base.Height + Theme.S(14)));
            Anchor = AnchorStyles.Right;
            Box = new TextBox { BorderStyle = BorderStyle.None, BackColor = Theme.Input, ForeColor = Theme.Fg, Font = Theme.Base, Text = text ?? "", UseSystemPasswordChar = password };
            int top = (Height - Box.PreferredHeight) / 2;
            Padding = new Padding(Theme.S(10), top, Theme.S(8), 0);
            Box.Dock = DockStyle.Fill;
            if (password)
            {
                var eye = new Label { Text = "", Font = Theme.Icon(11f), ForeColor = Theme.Dim, Dock = DockStyle.Right, Width = Theme.S(28), TextAlign = ContentAlignment.TopCenter, Cursor = Cursors.Hand, BackColor = Theme.Input };
                new ToolTip().SetToolTip(eye, I18n.T("Mostrar u ocultar la contraseña"));
                eye.Click += delegate
                {
                    Box.UseSystemPasswordChar = !Box.UseSystemPasswordChar;
                    eye.Text = Box.UseSystemPasswordChar ? "" : "";
                    eye.ForeColor = Box.UseSystemPasswordChar ? Theme.Dim : Theme.Accent;
                };
                Controls.Add(Box);
                Controls.Add(eye);
            }
            else Controls.Add(Box);
            Box.GotFocus += delegate { focused = true; Invalidate(); };
            Box.LostFocus += delegate { focused = false; Invalidate(); };
            Click += delegate { Box.Focus(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Theme.S(6)))
            {
                using (var b = new SolidBrush(Theme.Input)) g.FillPath(b, p);
                using (var pen = new Pen(focused ? Theme.Accent : Theme.Border, focused ? 1.5f : 1f)) g.DrawPath(pen, p);
            }
        }
    }

    /// <summary>Themed drop-down list; optional preview of each item in its own font.</summary>
    class DarkCombo : ComboBox
    {
        public bool FontPreview;
        readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        public DarkCombo()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
            BackColor = Theme.Input;
            ForeColor = Theme.Fg;
            Font = Theme.Base;
            ItemHeight = Math.Max(Theme.S(24), Theme.Base.Height + Theme.S(8));
            Width = Theme.S(320);
            Anchor = AnchorStyles.Right;
            MaxDropDownItems = 14;
        }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0xF)
            {
                int bw = SystemInformation.VerticalScrollBarWidth + 2;
                using (var g = Graphics.FromHwnd(Handle))
                {
                    var r = new Rectangle(Width - bw - 1, 1, bw, Height - 2);
                    using (var b = new SolidBrush(Theme.Input)) g.FillRectangle(b, r);
                    using (var f = Theme.Icon(8f))
                        TextRenderer.DrawText(g, "", f, r, Theme.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                    using (var pen = new Pen(Focused ? Theme.Accent : Theme.Border)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }
        }
        Font ItemFont(string name)
        {
            Font f;
            if (fonts.TryGetValue(name, out f)) return f;
            try { f = new Font(name, 11f); } catch { f = Font; }
            fonts[name] = f;
            return f;
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var b = new SolidBrush(sel ? Theme.Accent : Theme.Input)) e.Graphics.FillRectangle(b, e.Bounds);
            var item = Items[e.Index];
            string text = item.ToString();
            var f = Font;
            if (FontPreview && (e.State & DrawItemState.ComboBoxEdit) == 0)
            {
                var it = item as UiItem;
                f = ItemFont(it != null ? it.Key : text);
            }
            TextRenderer.DrawText(e.Graphics, text, f, new Rectangle(e.Bounds.X + Theme.S(6), e.Bounds.Y, e.Bounds.Width - Theme.S(6), e.Bounds.Height),
                sel ? Theme.OnAccent : Theme.Fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    class UiItem
    {
        public string Key, Text;
        public UiItem(string k, string t) { Key = k; Text = t; }
        public override string ToString() { return Text; }
    }

    /// <summary>Colour swatch that opens the colour picker.</summary>
    class Swatch : Owner
    {
        Color c;
        public event Action<int> Picked;
        public Swatch(int argb)
        {
            c = Color.FromArgb(argb);
            Size = new Size(Theme.S(64), Theme.S(30));
            Cursor = Cursors.Hand;
            Anchor = AnchorStyles.Right;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Theme.Round(new RectangleF(1, 1, Width - 3, Height - 3), Theme.S(6)))
            {
                using (var b = new SolidBrush(c)) g.FillPath(b, p);
                using (var pen = new Pen(Theme.Mix(Theme.Border, Theme.Fg, hv), 1.5f)) g.DrawPath(pen, p);
            }
        }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            using (var dlg = new ColorDialog { Color = c, FullOpen = true })
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    c = dlg.Color;
                    Invalidate();
                    var h = Picked;
                    if (h != null) h(c.ToArgb() | unchecked((int)0xFF000000));
                }
        }
    }

    /// <summary>A settings card: rows of (title + description) | control, with separators.
    /// Transparent corners and (optionally) semi-transparent fill over a background image.</summary>
    class Card : TableLayoutPanel
    {
        public Card()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            ColumnCount = 2;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.Transparent;
            Padding = new Padding(Theme.S(18), Theme.S(4), Theme.S(18), Theme.S(4));
            Margin = new Padding(0, 0, 0, Theme.S(22));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Theme.S(10)))
            {
                using (var b = new SolidBrush(Theme.CardFill)) e.Graphics.FillPath(b, p);
                using (var pen = new Pen(Theme.Border)) e.Graphics.DrawPath(pen, p);
            }
        }

        protected override void OnCellPaint(TableLayoutCellPaintEventArgs e)
        {
            base.OnCellPaint(e);
            if (e.Row > 0)
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Top, e.CellBounds.Right, e.CellBounds.Top);
        }

        public void Row(string title, string desc, Control c)
        {
            var left = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, BackColor = Color.Transparent,
                Margin = new Padding(0, Theme.S(12), Theme.S(16), Theme.S(12)), Anchor = AnchorStyles.Left };
            left.Controls.Add(new Label { Text = title, AutoSize = true, ForeColor = Theme.Fg, Font = Theme.Base, Margin = new Padding(0), BackColor = Color.Transparent });
            if (!string.IsNullOrEmpty(desc))
                left.Controls.Add(new Label { Text = desc, AutoSize = true, ForeColor = Theme.Dim, Font = Theme.Small, MaximumSize = new Size(Theme.S(440), 0), Margin = new Padding(0, Theme.S(2), 0, 0), BackColor = Color.Transparent });
            Controls.Add(left, 0, RowCount);
            if (c == null) c = new Label { AutoSize = true };
            c.Margin = new Padding(0, Theme.S(8), 0, Theme.S(8));
            Controls.Add(c, 1, RowCount);
            RowCount++;
        }

        public void Full(Control c)
        {
            c.Margin = new Padding(0, Theme.S(10), 0, Theme.S(10));
            Controls.Add(c, 0, RowCount);
            SetColumnSpan(c, 2);
            RowCount++;
        }

        public void Note(string text)
        {
            Full(new Label { Text = text, AutoSize = true, ForeColor = Theme.Dim, Font = Theme.Small, MaximumSize = new Size(Theme.S(760), 0), BackColor = Color.Transparent });
        }
    }

    /// <summary>Sidebar navigation entry with animated highlight.</summary>
    class NavButton : Owner
    {
        bool selected;
        float sel;
        readonly string icon;
        public bool Selected
        {
            get { return selected; }
            set
            {
                if (selected == value) return;
                selected = value;
                float start = sel, target = value ? 1 : 0;
                Anim.Run("nav" + GetHashCode(), 220, p => { sel = start + (target - start) * (float)p; if (!IsDisposed) Invalidate(); }, null);
            }
        }
        public NavButton(string icon, string text)
        {
            this.icon = icon;
            Text = text;
            Font = Theme.F(10.5f, FontStyle.Regular);
            Height = Math.Max(Theme.S(44), Font.Height + Theme.S(22));
            Cursor = Cursors.Hand;
            Dock = DockStyle.Top;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(Theme.S(10), Theme.S(3), Width - Theme.S(20), Height - Theme.S(6));
            float a = Math.Max(sel, hv * 0.6f);
            if (a > 0.01f)
                using (var p = Theme.Round(r, Theme.S(8)))
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), Theme.Mix(Theme.Side, Theme.Input, 0.5f + sel * 0.5f))))
                    g.FillPath(b, p);
            if (sel > 0.01f)
            {
                float h = r.Height * 0.5f * sel;
                using (var p = Theme.Round(new RectangleF(r.X, r.Y + (r.Height - h) / 2, Theme.S(3), Math.Max(1, h)), Theme.S(2)))
                using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
            }
            Color fg = Theme.Mix(Theme.Dim, Theme.Fg, Math.Max(sel, hv));
            using (var f = Theme.Icon(12f))
                TextRenderer.DrawText(g, icon, f, new Rectangle(Theme.S(24), 0, Theme.S(24), Height), Theme.Mix(fg, Theme.Accent, sel), TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(Theme.S(58) + (int)(Theme.S(3) * hv), 0, Width - Theme.S(60), Height), fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    /// <summary>Segmented selector (e.g. chart range) with sliding highlight.</summary>
    class Segmented : Owner
    {
        readonly string[] items;
        int sel;
        float pos;
        public event Action<int> Changed;
        public Segmented(string[] items, int sel)
        {
            this.items = items; this.sel = sel; pos = sel;
            Font = Theme.Small;
            int w = 0;
            foreach (var s in items) w += TextRenderer.MeasureText(s, Font).Width + Theme.S(22);
            Size = new Size(w + Theme.S(8), Math.Max(Theme.S(32), Font.Height + Theme.S(16)));
            Cursor = Cursors.Hand;
        }
        int[] Edges()
        {
            var x = new int[items.Length + 1];
            x[0] = Theme.S(4);
            for (int i = 0; i < items.Length; i++) x[i + 1] = x[i] + TextRenderer.MeasureText(items[i], Font).Width + Theme.S(22);
            return x;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Theme.S(8)))
            using (var b = new SolidBrush(Theme.Input)) g.FillPath(b, p);
            var x = Edges();
            int i0 = Math.Max(0, Math.Min(items.Length - 1, (int)Math.Floor(pos)));
            int i1 = Math.Min(items.Length - 1, i0 + 1);
            float f = pos - i0;
            float hx = x[i0] + (x[i1] - x[i0]) * f;
            float w0 = x[i0 + 1] - x[i0], w1 = x[i1 + 1] - x[i1];
            float hw = w0 + (w1 - w0) * f;
            using (var p = Theme.Round(new RectangleF(hx, Theme.S(4), hw, Height - Theme.S(8)), Theme.S(6)))
            using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
            for (int i = 0; i < items.Length; i++)
            {
                var r = new Rectangle(x[i], Theme.S(4), x[i + 1] - x[i], Height - Theme.S(8));
                float near = Math.Max(0, 1 - Math.Abs(pos - i));
                TextRenderer.DrawText(g, items[i], Font, r, Theme.Mix(Theme.Dim, Theme.OnAccent, near), TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            }
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            var x = Edges();
            for (int i = 0; i < items.Length; i++)
                if (e.X >= x[i] && e.X < x[i + 1] && i != sel)
                {
                    sel = i;
                    float start = pos, target = i;
                    Anim.Run(this, 220, p => { pos = start + (target - start) * (float)p; if (!IsDisposed) Invalidate(); }, null);
                    var h = Changed; if (h != null) h(i);
                }
        }
    }

    /// <summary>Scrollable page: title + sections of cards over the theme background; widths follow the window.</summary>
    class Page : FlowLayoutPanel
    {
        public Page(string title, string subtitle)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            FlowDirection = FlowDirection.TopDown;
            WrapContents = false;
            AutoScroll = true;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            Padding = new Padding(Theme.S(36), Theme.S(26), Theme.S(36), Theme.S(30));
            Controls.Add(new Label { Text = title, AutoSize = true, Font = Theme.Title, ForeColor = Theme.Fg, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, Theme.S(2)) });
            if (!string.IsNullOrEmpty(subtitle))
                Controls.Add(new Label { Text = subtitle, AutoSize = true, Font = Theme.Base, ForeColor = Theme.Dim, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, Theme.S(18)) });
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Theme.PaintBackground(e.Graphics, ClientRectangle);
        }

        protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); if (Theme.BgImage != null) Invalidate(true); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); if (Theme.BgImage != null) Invalidate(true); }

        public Card Section(string title)
        {
            if (title != null)
                Controls.Add(new Label { Text = title, AutoSize = true, Font = Theme.Section, ForeColor = Theme.Fg, BackColor = Color.Transparent, Margin = new Padding(Theme.S(2), Theme.S(4), 0, Theme.S(8)) });
            var c = new Card();
            Controls.Add(c);
            Fit();
            return c;
        }

        public int ContentWidth { get { return Math.Min(Theme.S(980), Math.Max(Theme.S(300), ClientSize.Width - Padding.Horizontal - SystemInformation.VerticalScrollBarWidth)); } }

        public void Fit()
        {
            int w = ContentWidth;
            foreach (Control c in Controls)
            {
                if (c is Label) { c.MaximumSize = new Size(w, 0); continue; }
                if (c.AutoSize) { c.MinimumSize = new Size(w, 0); c.MaximumSize = new Size(w, 100000); }
                else c.Width = w;
            }
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.DarkScroll(this); }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            SuspendLayout();
            Fit();
            ResumeLayout(true);
        }
    }

    /// <summary>Cross-fade + slide used when switching pages.</summary>
    class Transition : Control
    {
        readonly Bitmap from, to;
        float p;
        public Transition(Bitmap from, Bitmap to)
        {
            this.from = from; this.to = to;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Dock = DockStyle.Fill;
        }
        public float Progress { set { p = value; Invalidate(); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (from != null) g.DrawImageUnscaled(from, 0, 0); else Theme.PaintBackground(g, ClientRectangle);
            var cm = new ColorMatrix { Matrix33 = p };
            using (var ia = new ImageAttributes())
            {
                ia.SetColorMatrix(cm);
                int dy = (int)((1 - p) * Theme.S(26));
                g.DrawImage(to, new Rectangle(0, dy, to.Width, to.Height), 0, 0, to.Width, to.Height, GraphicsUnit.Pixel, ia);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { if (from != null) from.Dispose(); to.Dispose(); }
            base.Dispose(disposing);
        }
    }

    /// <summary>Clickable miniature of a theme.</summary>
    class ThemePreview : Owner
    {
        readonly Color bg, side, card, fg, dim, accent;
        readonly string name;
        readonly bool current;
        public ThemePreview(AppSettings t, string name, bool current)
        {
            bg = Color.FromArgb(t.UiBg); side = Color.FromArgb(t.UiSide); card = Color.FromArgb(t.UiCard);
            fg = Color.FromArgb(t.UiText); dim = Color.FromArgb(t.UiDim); accent = Color.FromArgb(t.UiAccent);
            this.name = name; this.current = current;
            Size = new Size(Theme.S(128), Theme.S(104));
            Margin = new Padding(0, 0, Theme.S(10), Theme.S(10));
            Cursor = Cursors.Hand;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float lift = Theme.S(3) * hv;
            var r = new RectangleF(Theme.S(2), Theme.S(2) + Theme.S(3) - lift, Width - Theme.S(5), Theme.S(70));
            using (var p = Theme.Round(r, Theme.S(8)))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                g.SetClip(p);
                using (var b = new SolidBrush(side)) g.FillRectangle(b, r.X, r.Y, r.Width * 0.28f, r.Height);
                using (var b = new SolidBrush(accent)) g.FillRectangle(b, r.X + Theme.S(6), r.Y + Theme.S(12), r.Width * 0.28f - Theme.S(12), Theme.S(5));
                using (var b = new SolidBrush(dim)) for (int i = 0; i < 3; i++) g.FillRectangle(b, r.X + Theme.S(6), r.Y + Theme.S(24 + i * 11), r.Width * 0.2f, Theme.S(3));
                using (var cp = Theme.Round(new RectangleF(r.X + r.Width * 0.34f, r.Y + Theme.S(10), r.Width * 0.6f, r.Height - Theme.S(20)), Theme.S(5)))
                using (var b = new SolidBrush(card)) g.FillPath(b, cp);
                using (var b = new SolidBrush(fg)) g.FillRectangle(b, r.X + r.Width * 0.4f, r.Y + Theme.S(18), r.Width * 0.3f, Theme.S(6));
                using (var b = new SolidBrush(accent)) g.FillEllipse(b, r.X + r.Width * 0.4f, r.Y + Theme.S(34), Theme.S(18), Theme.S(10));
                g.ResetClip();
                using (var pen = new Pen(current ? Theme.Accent : Theme.Mix(Theme.Border, Theme.Fg, hv * 0.6f), current ? Theme.S(2) : 1)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, I18n.T(name), Theme.Small, new Rectangle(0, (int)r.Bottom + Theme.S(6), Width, Theme.S(22)), current ? Theme.Fg : Theme.Dim, TextFormatFlags.HorizontalCenter);
        }
    }
}
