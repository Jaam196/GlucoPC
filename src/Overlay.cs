using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace GlucoPC
{
    /// <summary>Always-on-top, per-pixel transparent overlay (like an FPS counter).</summary>
    class OverlayForm : Form
    {
        readonly MainForm main;
        AppSettings S { get { return main.S; } }
        public bool Flash;
        /// <summary>An alarm is active: animate the number even if no level animation matches.</summary>
        public bool AlarmFx;
        bool flashOn;
        bool adjust;
        /// <summary>Adjust mode: highlighted border, always draggable, never click-through.</summary>
        public bool AdjustMode
        {
            get { return adjust; }
            set { adjust = value; ApplyClickThrough(); Render(); }
        }
        readonly ContextMenuStrip menu;
        public static float Dpi = 1f;

        const int WS_EX_LAYERED = 0x80000, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_TOPMOST = 0x8, WS_EX_NOACTIVATE = 0x08000000;

        public OverlayForm(MainForm m)
        {
            main = m;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Text = "GlucoPC Overlay";
            var p = new Point(S.OvX, S.OvY);
            if (!Screen.AllScreens.Any(sc => sc.WorkingArea.Contains(p.X + 5, p.Y + 5))) p = new Point(20, 20);
            Location = p;
            Size = new Size(10, 10);
            menu = CreateMenu(false);
            fxTimer.Tick += delegate { Render(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_NOACTIVATE;
                if (main != null && main.S != null && main.S.OvClickThrough) cp.ExStyle |= WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public void ApplyClickThrough()
        {
            if (!IsHandleCreated) return;
            int ex = Native.GetWindowLong(Handle, -20);
            if (S.OvClickThrough && !AdjustMode) ex |= WS_EX_TRANSPARENT; else ex &= ~WS_EX_TRANSPARENT;
            Native.SetWindowLong(Handle, -20, ex);
        }

        public void KeepOnTop()
        {
            if (IsHandleCreated && Visible)
                Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }

        Image ovImg;
        string ovImgPath;
        Image OvImage()
        {
            if (ovImgPath != S.OvBgImage)
            {
                ovImgPath = S.OvBgImage;
                if (ovImg != null) { ovImg.Dispose(); ovImg = null; }
                try { if (!string.IsNullOrEmpty(ovImgPath) && System.IO.File.Exists(ovImgPath)) ovImg = Theme.LoadImage(ovImgPath); }
                catch (Exception ex) { Log.E("Fondo overlay: " + ex.Message); }
            }
            return ovImg;
        }

        // ------------------------------------------------------------------ level animations
        public static readonly string[] FxKeys = { "none", "pulse", "heart", "shake", "bounce", "swing", "flash", "glow", "tint" };
        public static string FxName(string k)
        {
            switch (k)
            {
                case "pulse": return I18n.T("Latido");
                case "heart": return I18n.T("Latido doble (corazón)");
                case "shake": return I18n.T("Temblor");
                case "bounce": return I18n.T("Rebote");
                case "swing": return I18n.T("Balanceo");
                case "flash": return I18n.T("Destello");
                case "glow": return I18n.T("Resplandor");
                case "tint": return I18n.T("Color pulsante");
            }
            return I18n.T("Ninguna");
        }

        readonly System.Windows.Forms.Timer fxTimer = new System.Windows.Forms.Timer { Interval = 33 };
        DateTime fxStart;
        int fxMargin;
        ToolStripMenuItem silentItem;
        bool dragging;
        string testFx;
        DateTime testUntil;

        /// <summary>Preview the low ("low") or high ("high") animation for a few seconds.</summary>
        public void TestFx(string which)
        {
            testFx = which;
            testUntil = DateTime.Now.AddSeconds(6);
            fxStart = DateTime.Now;
            Render();
        }

        bool ActiveFx(out string a1, out string a2, out Color col)
        {
            a1 = a2 = "none";
            col = Color.Empty;
            string which = null;
            if (testFx != null && DateTime.Now < testUntil) which = testFx;
            else
            {
                testFx = null;
                var r = main.Engine.Store.Current;
                if (r != null && Gl.Now() - r.Time < S.ObsoleteMin * 60000L)
                {
                    if (S.OvFxLowEnabled && r.Mgdl <= S.OvFxLowLevel) which = "low";
                    else if (S.OvFxHighEnabled && r.Mgdl >= S.OvFxHighLevel) which = "high";
                }
            }
            if (which == "low") { a1 = S.OvFxLow1; a2 = S.OvFxLow2; col = Draw.C(S.OvFxLowColor); }
            else if (which == "high") { a1 = S.OvFxHigh1; a2 = S.OvFxHigh2; col = Draw.C(S.OvFxHighColor); }
            bool any = (a1 ?? "none") != "none" || (a2 ?? "none") != "none";
            if (!any && AlarmFx) { a1 = "heart"; a2 = "glow"; col = Draw.C(S.ColorAlarm); any = true; }
            return any;
        }

        /// <summary>Current animation state; offsets are in units of <paramref name="M"/>.</summary>
        class FxState { public float Scale = 1, Dx, Dy, Rot, Alpha = 1, Glow, Tint; public Color Col; }

        FxState CalcFx(string a1, string a2, Color col, float M, float scaleBoost)
        {
            var s = new FxState { Col = col };
            double t = (DateTime.Now - fxStart).TotalSeconds * Math.Max(0.2, S.OvFxSpeed / 100.0);
            float k = Math.Max(0.1f, S.OvFxIntensity / 100f);
            const double TAU = Math.PI * 2;
            foreach (var fx in new[] { a1, a2 })
            {
                switch (fx)
                {
                    case "pulse": s.Scale *= 1 + 0.09f * scaleBoost * k * (float)(0.5 + 0.5 * Math.Sin(TAU * t / 0.9)); break;
                    case "heart":
                        {
                            double p = (t % 1.1) / 1.1, v = 0;
                            if (p < 0.12) v = Math.Sin(p / 0.12 * Math.PI);
                            else if (p > 0.2 && p < 0.32) v = 0.7 * Math.Sin((p - 0.2) / 0.12 * Math.PI);
                            s.Scale *= 1 + 0.12f * scaleBoost * k * (float)v;
                            break;
                        }
                    case "shake": s.Dx += M * 0.45f * k * (float)Math.Sin(TAU * t * 9); s.Dy += M * 0.12f * k * (float)Math.Sin(TAU * t * 13); break;
                    case "bounce": s.Dy -= M * 0.75f * k * (float)Math.Abs(Math.Sin(Math.PI * t / 0.55)); break;
                    case "swing": s.Rot += 8f * scaleBoost * k * (float)Math.Sin(TAU * t / 1.2); break;
                    case "flash": s.Alpha *= 1 - 0.7f * k * (float)(0.5 + 0.5 * Math.Sin(TAU * t / 0.7)); break;
                    case "glow": s.Glow = Math.Max(s.Glow, k * (float)(0.35 + 0.65 * (0.5 + 0.5 * Math.Sin(TAU * t / 1.1)))); break;
                    case "tint": s.Tint = Math.Max(s.Tint, 0.85f * k * (float)(0.5 + 0.5 * Math.Sin(TAU * t / 0.8))); break;
                }
            }
            return s;
        }

        /// <summary>Animation applied only to the glucose number (null = none).</summary>
        FxState numFx;

        static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(a.A, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        /// <summary>Applies the animation(s) to the already composed overlay image.</summary>
        Bitmap ApplyFx(Bitmap src, string a1, string a2, Color col)
        {
            int W = src.Width, H = src.Height;
            int M = (int)Math.Max(8 * Dpi, Math.Max(W, H) * 0.16f);
            fxMargin = M;
            var st = CalcFx(a1, a2, col, M, 1);
            float scale = st.Scale, dx = st.Dx, dy = st.Dy, rot = st.Rot, alpha = st.Alpha, glow = st.Glow, tint = st.Tint;
            var dst = new Bitmap(W + 2 * M, H + 2 * M, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(dst))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                float cx = M + W / 2f + dx, cy = M + H / 2f + dy;
                if (glow > 0.01f)
                {
                    // soft halo made of concentric rounded rectangles
                    for (int i = 6; i >= 1; i--)
                    {
                        float e = M * 0.75f * i / 6f * glow;
                        int a = (int)(38 * glow * (7 - i) / 6f);
                        using (var b = new SolidBrush(Color.FromArgb(Math.Min(255, a), col)))
                        using (var p = RoundRect(new RectangleF(cx - W / 2f - e, cy - H / 2f - e, W + 2 * e, H + 2 * e), (S.OvCorner * Dpi) + e))
                            g.FillPath(b, p);
                    }
                }
                g.TranslateTransform(cx, cy);
                if (Math.Abs(rot) > 0.01f) g.RotateTransform(rot);
                g.ScaleTransform(scale, scale);
                var cm = new System.Drawing.Imaging.ColorMatrix();
                if (tint > 0.01f)
                {
                    cm.Matrix00 = cm.Matrix11 = cm.Matrix22 = 1 - tint;
                    cm.Matrix40 = tint * col.R / 255f;
                    cm.Matrix41 = tint * col.G / 255f;
                    cm.Matrix42 = tint * col.B / 255f;
                }
                cm.Matrix33 = Math.Max(0.25f, alpha);
                using (var ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    ia.SetColorMatrix(cm);
                    g.DrawImage(src, new Rectangle(-W / 2, -H / 2, W, H), 0, 0, W, H, GraphicsUnit.Pixel, ia);
                }
            }
            return dst;
        }

        public void ToggleFlash()
        {
            flashOn = !flashOn;
            if (Flash) Render();
        }

        public void ResetPosition()
        {
            Location = new Point(20 - fxMargin, 20 - fxMargin);
            S.OvX = 20; S.OvY = 20;
            S.Save();
            Render();
        }

        // ------------------------------------------------------------------ input
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && (!S.OvLocked || AdjustMode))
            {
                Native.ReleaseCapture();
                dragging = true;
                Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); // drag like a caption
                dragging = false;
                S.OvX = Left + fxMargin; S.OvY = Top + fxMargin;
                S.Save();
            }
            else if (e.Button == MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int step = e.Delta > 0 ? 1 : -1;
            if ((ModifierKeys & Keys.Control) != 0) S.OvScale = Clamp(S.OvScale + step * 10, 50, 400);
            else if ((ModifierKeys & Keys.Shift) != 0) S.OvBgOpacity = Clamp(S.OvBgOpacity + step * 5, 0, 100);
            else S.OvOpacity = Clamp(S.OvOpacity + step * 5, 10, 100);
            main.SettingsChanged(false);
        }

        static int Clamp(int v, int a, int b) { return Math.Max(a, Math.Min(b, v)); }

        /// <summary>Quick-settings menu, used on the overlay (right click) and in the tray icon.</summary>
        public ContextMenuStrip CreateMenu(bool tray)
        {
            var m = new ContextMenuStrip();
            var adj = new ToolStripMenuItem(I18n.T("Modo ajuste (ajuste rápido)..."), null, delegate { main.ShowQuick(); });
            adj.Font = new Font(adj.Font, FontStyle.Bold);
            m.Items.Add(adj);
            m.Items.Add("Abrir GlucoPC", null, delegate { main.ShowMain(); });
            m.Items.Add(I18n.T("Configuración completa..."), null, delegate { main.ShowSettings(3); });
            m.Items.Add(new ToolStripSeparator());
            var show = new ToolStripMenuItem(I18n.T("Mostrar overlay (Ctrl+Alt+G)"), null, delegate { S.OvEnabled = !S.OvEnabled; main.SettingsChanged(false); });
            m.Items.Add(show);
            var op = new ToolStripMenuItem(I18n.T("Opacidad general"));
            foreach (int v in new[] { 100, 90, 80, 70, 60, 50, 40, 30, 20 })
            {
                int vv = v;
                op.DropDownItems.Add(new ToolStripMenuItem(v + " %", null, delegate { S.OvOpacity = vv; main.SettingsChanged(false); }) { Tag = vv });
            }
            var bg = new ToolStripMenuItem(I18n.T("Opacidad del fondo"));
            foreach (int v in new[] { 0, 10, 20, 35, 50, 65, 80, 100 })
            {
                int vv = v;
                bg.DropDownItems.Add(new ToolStripMenuItem(v + " %", null, delegate { S.OvBgOpacity = vv; main.SettingsChanged(false); }) { Tag = vv });
            }
            var sz = new ToolStripMenuItem(I18n.T("Tamaño"));
            foreach (int v in new[] { 60, 80, 100, 125, 150, 200, 250, 300 })
            {
                int vv = v;
                sz.DropDownItems.Add(new ToolStripMenuItem(v + " %", null, delegate { S.OvScale = vv; main.SettingsChanged(false); }) { Tag = vv });
            }
            m.Items.Add(op); m.Items.Add(bg); m.Items.Add(sz);
            m.Items.Add(new ToolStripSeparator());
            var clock = new ToolStripMenuItem(I18n.T("Mostrar reloj (Ctrl+Alt+R)"), null, delegate { S.OvShowClock = !S.OvShowClock; main.SettingsChanged(false); });
            var chart = new ToolStripMenuItem(I18n.T("Mostrar mini gráfico"), null, delegate { S.OvShowChart = !S.OvShowChart; main.SettingsChanged(false); });
            var vert = new ToolStripMenuItem(I18n.T("Diseño vertical"), null, delegate { S.OvVertical = !S.OvVertical; main.SettingsChanged(false); });
            var lockp = new ToolStripMenuItem(I18n.T("Bloquear posición (Ctrl+Alt+L)"), null, delegate { S.OvLocked = !S.OvLocked; main.SettingsChanged(false); });
            var thru = new ToolStripMenuItem(I18n.T("Ignorar clics (Ctrl+Alt+T)"), null, delegate { S.OvClickThrough = !S.OvClickThrough; main.SettingsChanged(false); });
            m.Items.Add(clock); m.Items.Add(chart); m.Items.Add(vert); m.Items.Add(lockp); m.Items.Add(thru);
            m.Items.Add(new ToolStripSeparator());
            var unit = new ToolStripMenuItem(I18n.T("Unidad mmol/L"), null, delegate { S.UseMmol = !S.UseMmol; main.SettingsChanged(false); });
            m.Items.Add(unit);
            if (tray)
            {
                var sn = new ToolStripMenuItem(I18n.T("Posponer alarmas"));
                foreach (int mn in new[] { 30, 60, 90, 120, 240 }) { int mm = mn; sn.DropDownItems.Add(mn + I18n.T(" min"), null, delegate { main.Snooze(mm); }); }
                sn.DropDownItems.Add(I18n.T("Reanudar alarmas"), null, delegate { main.Alarms.SnoozeUntil = 0; });
                m.Items.Add(sn);
                silentItem = new ToolStripMenuItem(I18n.T("Modo notificación (sin sonido)"), null, delegate { S.AlarmSilent = !S.AlarmSilent; S.Save(); main.RebuildPages(); });
                m.Items.Add(silentItem);
                m.Items.Add(I18n.T("Actualizar ahora"), null, delegate { main.Engine.PollNow(false); });
            }
            var auto = new ToolStripMenuItem(I18n.T("Iniciar al encender el PC"), null, delegate { S.StartWithWindows = !S.StartWithWindows; Autostart.Set(S.StartWithWindows); S.Save(); });
            m.Items.Add(auto);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(I18n.T("Salir"), null, delegate { main.ExitApp(); });
            m.Opening += delegate
            {
                show.Checked = S.OvEnabled; clock.Checked = S.OvShowClock; chart.Checked = S.OvShowChart; vert.Checked = S.OvVertical;
                lockp.Checked = S.OvLocked; thru.Checked = S.OvClickThrough; unit.Checked = S.UseMmol; auto.Checked = S.StartWithWindows;
                if (silentItem != null) silentItem.Checked = S.AlarmSilent;
                foreach (ToolStripMenuItem i in op.DropDownItems) i.Checked = (int)i.Tag == S.OvOpacity;
                foreach (ToolStripMenuItem i in bg.DropDownItems) i.Checked = (int)i.Tag == S.OvBgOpacity;
                foreach (ToolStripMenuItem i in sz.DropDownItems) i.Checked = (int)i.Tag == S.OvScale;
            };
            return m;
        }

        // ------------------------------------------------------------------ rendering
        class El
        {
            public GraphicsPath Path;
            public RectangleF Ref;     // bounds of "0" in the same font, for baseline alignment
            public Color Color;
            public bool Strike;
            public bool IsArrow;
            public float Rate;
            public float W, H;
        }

        readonly Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>();
        FontFamily Fam(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "Segoe UI";
            FontFamily f;
            if (families.TryGetValue(name, out f)) return f;
            try { f = new FontFamily(name); } catch { f = new FontFamily("Segoe UI"); }
            families[name] = f;
            return f;
        }

        El Txt(string s, float size, Color c, string font, bool bold)
        {
            var e = new El { Color = c };
            var fam = Fam(font);
            var st = bold ? FontStyle.Bold : FontStyle.Regular;
            if (!fam.IsStyleAvailable(st)) st = fam.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
            var style = (int)st;
            e.Path = new GraphicsPath();
            e.Path.AddString(s, fam, style, size, PointF.Empty, StringFormat.GenericTypographic);
            using (var r = new GraphicsPath())
            {
                r.AddString("0", fam, style, size, PointF.Empty, StringFormat.GenericTypographic);
                e.Ref = r.GetBounds();
            }
            var b = e.Path.GetBounds();
            e.W = b.Right;
            if (b.Width <= 0) e.W = size * 0.3f;
            e.H = e.Ref.Height;
            return e;
        }

        public void Render()
        {
            if (!IsHandleCreated || !Visible) return;
            try
            {
                string a1, a2;
                Color col;
                bool active = ActiveFx(out a1, out a2, out col);
                if (active && !fxTimer.Enabled) { fxStart = DateTime.Now; fxTimer.Start(); }
                bool numberOnly = active && S.OvFxTarget != "all";
                numFx = numberOnly ? CalcFx(a1, a2, col, 1, 1.6f) : null;
                using (var bmp = Compose())
                {
                    if (numberOnly)
                        SetBitmap(bmp, (byte)(Clamp(S.OvOpacity, 5, 100) * 255 / 100));
                    else if (active)
                    {
                        using (var fx = ApplyFx(bmp, a1, a2, col))
                            SetBitmap(fx, (byte)(Clamp(S.OvOpacity, 5, 100) * 255 / 100));
                    }
                    else
                    {
                        if (fxTimer.Enabled) fxTimer.Stop();
                        fxMargin = 0;
                        SetBitmap(bmp, (byte)(Clamp(S.OvOpacity, 5, 100) * 255 / 100));
                    }
                }
            }
            catch (Exception ex) { Log.E("Overlay render: " + ex.Message); }
        }

        Bitmap Compose()
        {
            float sc = S.OvScale / 100f * Dpi;
            float big = 30 * sc, small = 15 * sc, pad = 7 * sc, gap = 9 * sc;
            var r = main.Engine.Store.Current;
            long now = Gl.Now();
            bool mmol = S.UseMmol;
            Color txt = Draw.C(S.OvTextColor);
            Color obs = Draw.C(S.ColorObsolete);
            bool old = r == null || now - r.Time >= S.ObsoleteMin * 60000L;
            Color vc = r == null || old ? obs : (S.OvColored ? Draw.ValueColor(S, r.Mgdl) : txt);

            var row1 = new List<El>();
            var row2 = new List<El>();
            var row3 = new List<El>();
            var val = Txt(r == null ? "---" : Gl.Fmt(r.Mgdl, mmol), big, vc, S.OvFont, S.OvBold);
            val.Strike = r != null && old;
            row1.Add(val);
            if (S.OvShowUnit) row1.Add(Txt(Gl.Unit(mmol), small, txt, S.OvFontText, S.OvBoldText));
            if (S.OvShowArrow && r != null && now - r.Time < 5 * 60000 && !float.IsNaN(r.Rate))
                row1.Add(new El { IsArrow = true, Rate = r.Rate, Color = vc, W = big * 0.8f, H = big * 0.8f, Ref = new RectangleF(0, 0, big * 0.8f, big * 0.8f) });

            var info = new List<string>();
            if (r != null)
            {
                if (S.OvShowDelta) info.Add(Gl.FmtDelta(r.Delta, mmol));
                if (S.OvShowTime) info.Add(S.RelativeTime ? Gl.Ago(r.Time, now) : Gl.T(r.Time));
                if (S.OvShowOtherUnit) info.Add(Gl.Fmt(r.Mgdl, !mmol) + " " + Gl.Unit(!mmol));
                if (S.OvShowIobCob)
                {
                    if (!float.IsNaN(r.Iob)) info.Add(r.Iob.ToString("0.00") + "U");
                    if (!float.IsNaN(r.Cob)) info.Add(r.Cob.ToString("0") + "g");
                }
            }
            var infoRow = S.OvVertical ? row2 : row1;
            foreach (var s in info) infoRow.Add(Txt(s, small, txt, S.OvFontText, S.OvBoldText));

            if (S.OvShowClock)
            {
                string fmt = (S.OvClock24 ? "HH:mm" : "h:mm") + (S.OvClockSeconds ? ":ss" : "") + (S.OvClock24 ? "" : " tt");
                var ck = Txt(Gl.T(DateTime.Now, S.OvClockSeconds), S.OvVertical ? big * 0.7f : small * 1.25f, txt, S.OvFontClock, S.OvBoldClock);
                if (S.OvVertical) row3.Add(ck);
                else if (S.OvClockFirst) row1.Insert(0, ck);
                else row1.Add(ck);
            }

            var rows = new List<List<El>> { row1 };
            if (row2.Count > 0) rows.Add(row2);
            if (row3.Count > 0) { if (S.OvClockFirst && S.OvVertical) rows.Insert(0, row3); else rows.Add(row3); }

            float contentW = 0, contentH = 0;
            var rowH = new List<float>();
            foreach (var row in rows)
            {
                float w = row.Sum(e => e.W) + gap * (row.Count - 1);
                float h = row.Max(e => e.H);
                contentW = Math.Max(contentW, w);
                rowH.Add(h);
                contentH += h;
            }
            float rowGap = 6 * sc;
            contentH += rowGap * (rows.Count - 1);
            float chartH = 0;
            if (S.OvShowChart)
            {
                contentW = Math.Max(contentW, 150 * sc);
                chartH = 42 * sc;
                contentH += rowGap + chartH;
            }
            float outline = S.OvOutline ? Math.Max(2f, big * 0.09f) : 0;
            int W = (int)Math.Ceiling(contentW + pad * 2 + outline * 2);
            int H = (int)Math.Ceiling(contentH + pad * 2 + outline * 2);

            // number-only animation: transparent margin so the number can move past the box edge
            int NM = numFx != null ? (int)Math.Ceiling(val.H * 0.6f) : 0;
            fxMargin = NM;
            var bmp = new Bitmap(Math.Max(W, 4) + 2 * NM, Math.Max(H, 4) + 2 * NM, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.TranslateTransform(NM, NM);
                W = Math.Max(W, 4); H = Math.Max(H, 4);
                // background: alpha never 0, so the overlay can still be grabbed with the mouse
                int ba = Math.Max(1, S.OvBgOpacity * 255 / 100);
                Color bgc = Color.FromArgb(ba, Draw.C(S.OvBgColor));
                if (Flash && flashOn) bgc = Color.FromArgb(Math.Max(170, ba), Draw.C(S.ColorAlarm));
                using (var b = new SolidBrush(bgc))
                using (var path = RoundRect(new RectangleF(0, 0, W - 1, H - 1), S.OvCorner * sc))
                {
                    g.FillPath(b, path);
                    var img = OvImage();
                    if (img != null && !(Flash && flashOn) && S.OvBgOpacity > 0)
                    {
                        // imported background image, cover-scaled and clipped to the rounded box
                        g.SetClip(path);
                        float isc = Math.Max(W / (float)img.Width, H / (float)img.Height);
                        float iw = img.Width * isc, ih = img.Height * isc;
                        var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = S.OvBgOpacity / 100f };
                        using (var ia = new System.Drawing.Imaging.ImageAttributes())
                        {
                            ia.SetColorMatrix(cm);
                            g.DrawImage(img, new Rectangle((int)((W - iw) / 2), (int)((H - ih) / 2), (int)iw, (int)ih), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                        }
                        g.ResetClip();
                    }
                }
                if (adjust)
                    using (var pen = new Pen(Color.FromArgb(255, 255, 200, 0), Math.Max(2f, 2 * Dpi)) { DashStyle = DashStyle.Dash })
                    using (var path = RoundRect(new RectangleF(1, 1, W - 3, H - 3), S.OvCorner * sc))
                        g.DrawPath(pen, path);

                float y = pad + outline;
                for (int i = 0; i < rows.Count; i++)
                {
                    float x = pad + outline;
                    float cy = y + rowH[i] / 2;
                    foreach (var e in rows[i])
                    {
                        if (e.IsArrow)
                            Draw.Arrow(g, new RectangleF(x, cy - e.H / 2, e.W, e.H), e.Rate, e.Color, S.OvOutline);
                        else
                            DrawEl(g, e, x, cy - e.Ref.Height / 2 - e.Ref.Y, outline, e == val ? numFx : null);
                        x += e.W + gap;
                    }
                    y += rowH[i] + rowGap;
                }
                if (S.OvShowChart)
                {
                    var vals = main.Engine.Store.Range(now - S.OvChartHours * 3600000L, now);
                    Draw.Chart(g, new RectangleF(pad + outline, y, contentW, chartH), vals, now - S.OvChartHours * 3600000L, now, S, false, null, Color.Empty, Color.Empty);
                }
            }
            foreach (var row in rows) foreach (var e in row) if (e.Path != null) e.Path.Dispose();
            return bmp;
        }

        void DrawEl(Graphics g, El e, float x, float y, float outline, FxState fx = null)
        {
            using (var m = new Matrix())
            {
                m.Translate(x, y);
                e.Path.Transform(m);
            }
            Color fill = e.Color;
            int outA = 190;
            if (fx != null)
            {
                // animate only this element: scale/rotate around its centre, then move
                var bb0 = e.Path.GetBounds();
                float cx = bb0.X + bb0.Width / 2, cy = bb0.Y + bb0.Height / 2, u = e.H;
                using (var m = new Matrix())
                {
                    m.Translate(cx + fx.Dx * u * 0.55f, cy + fx.Dy * u * 0.55f);
                    if (Math.Abs(fx.Rot) > 0.01f) m.Rotate(fx.Rot);
                    m.Scale(fx.Scale, fx.Scale);
                    m.Translate(-cx, -cy);
                    e.Path.Transform(m);
                }
                if (fx.Tint > 0.01f) fill = Mix(fill, fx.Col, fx.Tint);
                int a = (int)(255 * Math.Max(0.2f, fx.Alpha));
                fill = Color.FromArgb(a, fill);
                outA = outA * a / 255;
                if (fx.Glow > 0.01f)
                    for (int i = 5; i >= 1; i--)
                        using (var pen = new Pen(Color.FromArgb((int)(45 * fx.Glow * (6 - i) / 5f), fx.Col), u * 0.07f * i * (0.5f + fx.Glow)) { LineJoin = LineJoin.Round })
                            g.DrawPath(pen, e.Path);
            }
            if (outline > 0)
                using (var pen = new Pen(Color.FromArgb(outA, 0, 0, 0), outline) { LineJoin = LineJoin.Round })
                    g.DrawPath(pen, e.Path);
            using (var b = new SolidBrush(fill)) g.FillPath(b, e.Path);
            if (e.Strike)
            {
                var bb = e.Path.GetBounds();
                float sy = bb.Top + bb.Height * 0.55f;
                using (var pen = new Pen(e.Color, Math.Max(2f, bb.Height * 0.09f)))
                    g.DrawLine(pen, bb.Left - 2, sy, bb.Right + 2, sy);
            }
        }

        static GraphicsPath RoundRect(RectangleF r, float rad)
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

        void SetBitmap(Bitmap bmp, byte opacity)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                hBmp = bmp.GetHbitmap(Color.FromArgb(0));
                old = Native.SelectObject(memDc, hBmp);
                var size = new Native.SIZE(bmp.Width, bmp.Height);
                var src = new Native.POINT(0, 0);
                var top = dragging ? new Native.POINT(Left, Top) : new Native.POINT(S.OvX - fxMargin, S.OvY - fxMargin);
                var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = opacity, AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, screenDc, ref top, ref size, memDc, ref src, 0, ref blend, 2);
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screenDc);
                if (hBmp != IntPtr.Zero) { Native.SelectObject(memDc, old); Native.DeleteObject(hBmp); }
                Native.DeleteDC(memDc);
            }
        }
    }
}
