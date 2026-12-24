// Wi-Fi Antennes - aide au placement des antennes Wi-Fi
// Fenetre principale, theme et controles graphiques. Le moteur de mesure est dans Engine.cs.
// Compilation : voir build.ps1 (csc .NET Framework 4.x, aucune dependance).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Wi-Fi Antennes")]
[assembly: System.Reflection.AssemblyProduct("Wi-Fi Antennes")]
[assembly: System.Reflection.AssemblyDescription("Aide au placement des antennes Wi-Fi")]
[assembly: System.Reflection.AssemblyVersion("2.2.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.2.0.0")]
// Securite : les DLL natives (wlanapi.dll) ne sont chargees que depuis System32,
// jamais depuis le dossier de l'exe ou le dossier courant (anti DLL hijacking).
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace WifiAntennes
{
    // ------------------------------------------------------------------ Theme
    static class Theme
    {
        // Deux palettes, memes roles. Aucune teinte ne doit exister dans les deux : Basculer s'en sert pour convertir les controles.
        public static Color Bg, Card, Hover, Border, Track, Fg, Muted, Accent, Good, Bad, Warn, Side;
        public static Color Bon, Moyen, Perime, BoisSurvol, EteintTexte, EteintBout;
        public static bool Sombre;

        static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static Theme() { Palette(false); }

        public static void Palette(bool sombre)
        {
            Sombre = sombre;
            Bg = Card = Side = C(sombre ? 0x211C17 : 0xF8F3E7);
            Hover = C(sombre ? 0x352C24 : 0xF0E8D5);
            Border = C(sombre ? 0x4A3F33 : 0xDDD2BC);
            Track = C(sombre ? 0x40362C : 0xE8DEC8);
            Fg = Warn = C(sombre ? 0xF0E6D2 : 0x3A3129);
            Muted = C(sombre ? 0xBCAE96 : 0x645949);
            Accent = Good = C(sombre ? 0x8FB8AC : 0x4F7068);
            Bad = C(sombre ? 0xE58F84 : 0xA83F38);
            Bon = C(sombre ? 0x7FA396 : 0x627E72);
            Moyen = C(sombre ? 0xB7A17C : 0x7D705C);
            Perime = C(sombre ? 0x7C705F : 0xAA9E88);
            BoisSurvol = C(sombre ? 0x6E5942 : 0xE0CEAA);
            EteintTexte = C(sombre ? 0x8A7E6C : 0x968C7A);
            EteintBout = C(sombre ? 0x51463A : 0xCDC1A8);
            Patte.Palette(sombre);
        }

        static Color[] Teintes()
        {
            return new[] { Bg, Hover, Border, Track, Fg, Muted, Accent, Bad, Bon, Moyen, Perime, BoisSurvol, EteintTexte, EteintBout,
                Patte.Bois, Patte.BoisClair, Patte.Toit, Patte.Papier, Patte.BoutNeutre };
        }

        static Color[] avant = new Color[0], apres = new Color[0];
        // Couleur gardee dans des donnees (barres d'un test deja fait) : rend son equivalent dans la palette affichee
        public static Color Actuelle(Color c)
        {
            for (int i = 0; i < avant.Length; i++) if (avant[i].ToArgb() == c.ToArgb()) return apres[i];
            return c;
        }

        // Change de palette sans fermer la fenetre : chaque couleur posee sur un controle passe a son equivalent
        public static void Basculer(Form f, bool sombre)
        {
            avant = Teintes();
            Palette(sombre);
            apres = Teintes();
            Func<Color, Color> eq = Actuelle;
            Action<Control> convertir = null;
            convertir = c =>
            {
                foreach (Control enfant in c.Controls) convertir(enfant);   // enfants d'abord : ils heritent parfois du parent
                Color fond = eq(c.BackColor), texte = eq(c.ForeColor);
                c.BackColor = fond; c.ForeColor = texte;
                var b = c as IconButton;
                if (b != null) b.Bout = eq(b.Bout);
            };
            convertir(f);
            Habiller(f);
            f.Invalidate(true);
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int taille);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);

        // Barre de titre et ascenseurs dessines par Windows
        public static void Habiller(Control c)
        {
            try
            {
                var f = c as Form;
                if (f != null && f.TopLevel) { int v = Sombre ? 1 : 0; DwmSetWindowAttribute(f.Handle, 20, ref v, 4); }
                if (c is ListBox || c is TextBoxBase) SetWindowTheme(c.Handle, Sombre ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch { }
            foreach (Control enfant in c.Controls) Habiller(enfant);
        }

        public const string GHome = "\uE80F", GLive = "\uE7AD", GPro = "\uE9D9", GBolt = "\uE945", GBulb = "\uE82F",
            GLock = "\uE72E", GCopy = "\uE8C8", GDoc = "\uE8A5", GGear = "\uE713", GUndo = "\uE7A7", GWarn = "\uE7BA", GInfo = "\uE946", GLink = "\uE839";
        public const double Min = -95, Max = -45;
        public static string IconFontName = "Segoe MDL2 Assets";

        public const string GWifi = "", GStar = "", GPin = "", GEdit = "",
            GRefresh = "", GVolume = "", GPinTop = "", GSave = "",
            GUp = "", GDown = "", GFlat = "",
            GTest = "", GPlay = "", GSkip = "", GAdd = "", GCheck = "", GCancel = "";

        public static void Init()
        {
            Patte.Charger();
            using (var fc = new InstalledFontCollection())
                foreach (var f in fc.Families)
                    if (f.Name == "Segoe Fluent Icons") { IconFontName = f.Name; break; }
        }

        public static Font Icon(float size) { return new Font(IconFontName, size, FontStyle.Regular, GraphicsUnit.Point); }
        public static Font Ui(float size, FontStyle st = FontStyle.Regular) { return size >= 12f && st == FontStyle.Bold ? Patte.Titre(size * 1.2f) : Patte.Texte(size, st); }

        public static Color LevelColor(double d)
        {
            if (d >= -60) return Accent;
            if (d >= -67) return Bon;
            if (d >= -72) return Moyen;
            if (d >= -78) return Fg;
            return Bad;
        }

        public static string LevelName(double d)
        {
            if (d >= -60) return "Excellent";
            if (d >= -67) return "Bon";
            if (d >= -72) return "Moyen";
            if (d >= -78) return "Faible";
            return "Très faible";
        }

        public static string Fmt(double d) { return d.ToString("0.#"); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // ------------------------------------------------------------------ Controles graphiques
    class Card : Panel
    {
        public string Title;
        public Card(string title)
        {
            Title = title;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            float k = g.DpiX / 96f;
            if (!string.IsNullOrEmpty(Title))
                using (var f = Patte.Titre(13f))
                using (var tb = new SolidBrush(Theme.Fg))
                {
                    g.DrawString(Title, f, tb, 0, -1 * k);
                    Patte.Trait(g, Theme.Fg, 2 * k, 20 * k, Width - 6 * k, 6 * k);
                }
        }
    }

    class Canvas : Control
    {
        public Canvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }
    }

    class Dial : Canvas
    {
        public double? Value, Best, Ref;

        static float Ang(double d)
        {
            double t = (d - Theme.Min) / (Theme.Max - Theme.Min);
            if (t < 0) t = 0; if (t > 1) t = 1;
            return (float)(150 + 240 * t);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(BackColor);
            float k = g.DpiX / 96f;
            float D = Math.Min(Width - 30 * k, (Height - 12 * k) * 1.33f);
            float cx = Width / 2f, top = 6 * k;
            var outer = new RectangleF(cx - D / 2, top, D, D);
            float tw = 16 * k;

            // zones de couleur (anneau fin exterieur)
            double[] z = { -95, -78, -72, -67, -60, -45 };
            var zr = RectangleF.Inflate(outer, -3 * k, -3 * k);
            for (int i = 0; i < 5; i++)
            {
                float a0 = Ang(z[i]), a1 = Ang(z[i + 1]);
                using (var p = new Pen(Theme.LevelColor(z[i] + 0.1), 3 * k))
                    g.DrawArc(p, zr, a0 + 0.8f, a1 - a0 - 1.6f);
            }

            // piste + valeur
            var track = RectangleF.Inflate(outer, -(12 * k + tw / 2), -(12 * k + tw / 2));
            using (var p = new Pen(Theme.Track, tw))
            {
                g.DrawArc(p, track, 150, 240);
            }
            if (Value.HasValue)
            {
                float sweep = Ang(Value.Value) - 150;
                if (sweep < 1) sweep = 1;
                using (var p = new Pen(Theme.LevelColor(Value.Value), tw))
                {
                    g.DrawArc(p, track, 150, sweep);
                }
            }

            float tcx = track.X + track.Width / 2, tcy = track.Y + track.Height / 2, tr = track.Width / 2;
            Action<double, Color> tick = (d, col) =>
            {
                double a = Ang(d) * Math.PI / 180;
                float r1 = tr - tw / 2 - 3 * k, r2 = tr + tw / 2 + 3 * k;
                using (var p = new Pen(col, 3 * k))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, tcx + r1 * (float)Math.Cos(a), tcy + r1 * (float)Math.Sin(a),
                                  tcx + r2 * (float)Math.Cos(a), tcy + r2 * (float)Math.Sin(a));
                }
            };
            if (Ref.HasValue) tick(Ref.Value, Theme.Accent);
            if (Best.HasValue) tick(Best.Value, Theme.Fg);

            // bornes de l'echelle
            using (var f = Theme.Ui(7.5f))
            using (var b = new SolidBrush(Theme.Muted))
            {
                double a0 = 150 * Math.PI / 180, a1 = 30 * Math.PI / 180;
                float rr = tr + 4 * k;
                g.DrawString("-95", f, b, tcx + rr * (float)Math.Cos(a0) - 8 * k, tcy + rr * (float)Math.Sin(a0) - 6 * k);
                g.DrawString("-45", f, b, tcx + rr * (float)Math.Cos(a1) - 12 * k, tcy + rr * (float)Math.Sin(a1) - 6 * k);
            }

            // textes centraux
            string v = Value.HasValue ? Theme.Fmt(Value.Value) : "—";
            Color vc = Value.HasValue ? Theme.LevelColor(Value.Value) : Theme.Muted;
            using (var f = Patte.Titre(40f))
            using (var b = new SolidBrush(vc))
            {
                var sz = g.MeasureString(v, f);
                g.DrawString(v, f, b, tcx - sz.Width / 2, tcy - sz.Height * 0.72f);
            }
            using (var f = Theme.Ui(9.5f))
            using (var b = new SolidBrush(Theme.Muted))
            {
                var sz = g.MeasureString("dBm", f);
                g.DrawString("dBm", f, b, tcx - sz.Width / 2, tcy + 6 * k);
            }
            string lvl = Value.HasValue ? Theme.LevelName(Value.Value) : "Recherche…";
            using (var f = Patte.Titre(16f))
            using (var b = new SolidBrush(vc))
            {
                var sz = g.MeasureString(lvl, f);
                g.DrawString(lvl, f, b, tcx - sz.Width / 2, tcy + 26 * k);
            }
        }
    }

    class Graph : Canvas
    {
        public List<double> Data = new List<double>();
        public double? Ref;
        public int MaxPts = 72;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);
            float k = g.DpiX / 96f;
            double lo = -90, hi = -50;
            float L = 30 * k, R = Width - 6 * k, T = 6 * k, B = Height - 6 * k;
            Func<double, float> Y = d =>
            {
                double c = Math.Max(lo, Math.Min(hi, d));
                return (float)(B - (B - T) * (c - lo) / (hi - lo));
            };

            double[] z = { -90, -78, -72, -67, -60, -50 };
            for (int i = 0; i < 5; i++)
                using (var b = new SolidBrush(Color.FromArgb(20, Theme.LevelColor(z[i] + 0.1))))
                    g.FillRectangle(b, L, Y(z[i + 1]), R - L, Y(z[i]) - Y(z[i + 1]));

            using (var f = Theme.Ui(7.5f))
            using (var b = new SolidBrush(Theme.Muted))
                foreach (double t in new double[] { -78, -72, -67, -60 })
                {
                    float y = Y(t);
                    using (var p = new Pen(Color.FromArgb(90, Theme.LevelColor(t + 0.1))))
                    {
                        p.DashStyle = DashStyle.Dash;
                        g.DrawLine(p, L, y, R, y);
                    }
                    g.DrawString(t.ToString(), f, b, 0, y - 7 * k);
                }

            if (Ref.HasValue)
                using (var p = new Pen(Theme.Accent, 1.5f * k))
                {
                    p.DashStyle = DashStyle.Dot;
                    g.DrawLine(p, L, Y(Ref.Value), R, Y(Ref.Value));
                }

            if (Data.Count >= 2)
            {
                int start = Math.Max(0, Data.Count - MaxPts);
                float step = (R - L) / (MaxPts - 1);
                var pts = new List<PointF>();
                for (int i = start; i < Data.Count; i++) pts.Add(new PointF(L + (i - start) * step, Y(Data[i])));
                var area = new List<PointF>(pts);
                area.Add(new PointF(pts[pts.Count - 1].X, B));
                area.Add(new PointF(pts[0].X, B));
                using (var b = new SolidBrush(Color.FromArgb(24, Theme.Fg))) g.FillPolygon(b, area.ToArray());
                using (var p = new Pen(Theme.Fg, 2 * k)) { p.LineJoin = LineJoin.Round; g.DrawLines(p, pts.ToArray()); }
                var last = pts[pts.Count - 1];
                using (var b = new SolidBrush(Theme.LevelColor(Data[Data.Count - 1])))
                    g.FillEllipse(b, last.X - 5 * k, last.Y - 5 * k, 10 * k, 10 * k);
            }
            else
            {
                using (var f = Theme.Ui(10f))
                using (var b = new SolidBrush(Theme.Muted))
                {
                    string s = "En attente des premières mesures…";
                    var sz = g.MeasureString(s, f);
                    g.DrawString(s, f, b, (Width - sz.Width) / 2, (Height - sz.Height) / 2);
                }
            }
        }
    }

    class IconButton : Control
    {
        public string Glyph;
        public bool Toggle, Checked, Primary, Radio;
        public Color Bout = Patte.BoutNeutre;   // couleur de la pointe : dit le type d'action
        bool hover, bas;
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        public IconButton(string glyph, string text)
        {
            Glyph = glyph; Text = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Theme.Ui(9.5f);
            BackColor = Theme.Bg;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { if (!Enabled) return; if (Radio) Checked = true; else if (Toggle) Checked = !Checked; Invalidate(); base.OnClick(e); }

        protected override void OnMouseDown(MouseEventArgs e) { bas = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { bas = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            float k = g.DpiX / 96f, dy = 0;
            bool planche = !Toggle && (!Radio || Checked);
            Color fgc = !Enabled ? Theme.EteintTexte : ((planche || hover || (Toggle && Checked)) ? Theme.Fg : Theme.Muted);
            float tx = 30 * k;
            if (planche)
            {
                float relief = Enabled ? 3 * k : 0;
                bool enfonce = bas && Enabled;
                Color bout = !Enabled ? Theme.EteintBout : ((Primary || Radio) ? Theme.Accent : Bout);
                Color bois = !Enabled ? Theme.Hover : (hover && !Radio ? Theme.BoisSurvol : Patte.Bois);
                Patte.Panneau(g, new RectangleF(0, 0, Width - 1, Height - 1), bois, bout, relief, enfonce);
                dy = (enfonce ? 0.5f : -1.5f) * k;
                if (!Enabled) dy = 0;
            }
            else if (Toggle)
            {
                // interrupteur : petit panneau qui se retourne, a droite et vert = active
                var r = new RectangleF(8 * k, Height / 2f - 7.5f * k, 28 * k, 15 * k);
                var etat = g.Save();
                if (!Checked) { g.TranslateTransform(2 * r.X + r.Width, 0); g.ScaleTransform(-1, 1); }
                Patte.Panneau(g, r, Checked ? Theme.Accent : Patte.Bois, Checked ? Theme.Accent : Patte.BoutNeutre, 0, false);
                g.Restore(etat);
                tx = 42 * k;
            }
            if (!Toggle)
                using (var fi = Theme.Icon(11f)) using (var b = new SolidBrush(fgc))
                {
                    var sz = g.MeasureString(Glyph, fi);
                    g.DrawString(Glyph, fi, b, 10 * k, (Height - sz.Height) / 2 + 1 * k + dy);
                }
            // le texte s'arrete avant la pointe peinte : corps reduit si besoin, jusqu'a 80 %
            float taille = Font.SizeInPoints * 1.2f, place = Width - tx - (planche ? Height * 0.66f : 2 * k);
            using (var essai = Patte.Bouton(taille))
            {
                float large = g.MeasureString(Text, essai).Width;
                if (large > place) taille *= Math.Max(0.8f, place / large);
            }
            using (var f = Patte.Bouton(taille)) using (var b = new SolidBrush(fgc))
            {
                var sz = g.MeasureString(Text, f);
                g.DrawString(Text, f, b, tx, (Height - sz.Height) / 2 + dy);
            }
        }
    }

    // Liste deroulante dessinee aux couleurs du theme (celle de Windows reste blanche en sombre)
    class Liste : ComboBox
    {
        public Liste()
        {
            DropDownStyle = ComboBoxStyle.DropDownList; DrawMode = DrawMode.OwnerDrawFixed; FlatStyle = FlatStyle.Flat;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        static void Texte(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        protected override void OnSelectedIndexChanged(EventArgs e) { Invalidate(); base.OnSelectedIndexChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float k = g.DpiX / 96f;
            g.Clear(Patte.Papier);
            using (var p = new Pen(Focused ? Theme.Accent : Theme.Muted, 1.5f * k)) g.DrawRectangle(p, 0.75f * k, 0.75f * k, Width - 1.5f * k, Height - 1.5f * k);
            Texte(g, SelectedItem as string ?? "", Font, Theme.Fg, new Rectangle((int)(6 * k), 0, (int)(Width - 32 * k), Height));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = Width - 15 * k, cy = Height / 2f;
            using (var p = new Pen(Theme.Fg, 1.8f * k)) g.DrawLines(p, new[] { new PointF(cx - 5 * k, cy - 2.5f * k), new PointF(cx, cy + 2.5f * k), new PointF(cx + 5 * k, cy - 2.5f * k) });
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool choisi = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(choisi ? Patte.Bois : Patte.Papier)) e.Graphics.FillRectangle(b, e.Bounds);
            Texte(e.Graphics, Items[e.Index] as string ?? "", Font, Theme.Fg, new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height));
        }
    }

    // ------------------------------------------------------------------ Boite de saisie
    static class Prompt
    {
        static Point SP(float k, int x, int y) { return new Point((int)Math.Round(x * k), (int)Math.Round(y * k)); }
        static Size SZ(float k, int w, int h) { return new Size((int)Math.Round(w * k), (int)Math.Round(h * k)); }
        public static string Ask(IWin32Window owner, string title, string message, string def)
        {
            using (var f = new Form())
            {
                float k; using (var g0 = f.CreateGraphics()) k = g0.DpiX / 96f;
                f.AutoScaleMode = AutoScaleMode.None;
                f.Text = title; f.BackColor = Theme.Bg; f.ForeColor = Theme.Fg; f.Font = Theme.Ui(10f);
                f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MinimizeBox = false; f.MaximizeBox = false;
                f.StartPosition = FormStartPosition.CenterParent; f.ShowInTaskbar = false; f.TopMost = true;
                f.ClientSize = SZ(k, 420, 136);
                var l = new Label { Text = message, Location = SP(k, 16, 14), Size = SZ(k, 390, 22) };
                var tb = new TextBox { Text = def, Location = SP(k, 18, 42), Size = SZ(k, 384, 26), BackColor = Patte.Papier, ForeColor = Theme.Fg, BorderStyle = BorderStyle.FixedSingle };
                var ok = new IconButton(Theme.GCheck, "Enregistrer") { Primary = true, Location = SP(k, 160, 84), Size = SZ(k, 124, 36) };
                var ca = new IconButton(Theme.GCancel, "Annuler") { Location = SP(k, 296, 84), Size = SZ(k, 108, 36) };
                ok.Click += (s, e) => f.DialogResult = DialogResult.OK;
                ca.Click += (s, e) => f.DialogResult = DialogResult.Cancel;
                tb.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; f.DialogResult = DialogResult.OK; }
                    else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; f.DialogResult = DialogResult.Cancel; }
                };
                f.Controls.AddRange(new Control[] { l, tb, ok, ca });
                tb.MaxLength = 200;
                f.Load += (s, e) => Theme.Habiller(f);
                f.Shown += (s, e) => { tb.SelectAll(); tb.Focus(); };
                return f.ShowDialog(owner) == DialogResult.OK ? tb.Text.Trim() : null;
            }
        }
    }

}
