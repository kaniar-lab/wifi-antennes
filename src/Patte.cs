// Wi-Fi Antennes - patte graphique kaniar-lab : blanc ocre, encre et vert, panneaux de bois, trait de pinceau, lambrequin.
// Memes regles que la charte de Vey out kouran : 2 couleurs au plus, rouge reserve aux alertes, relief sur ce qui se clique.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace WifiAntennes
{
    static class Patte
    {
        public static Color Bois, BoisClair, Toit, Papier, BoutNeutre;
        static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        public static void Palette(bool sombre)
        {
            Bois = C(sombre ? 0x5A4836 : 0xE9D9B8);
            BoisClair = C(sombre ? 0x66533F : 0xF8EFDB);
            Toit = C(sombre ? 0x31281F : 0xEBDFC6);
            Papier = C(sombre ? 0x2A231C : 0xFDFAF2);
            BoutNeutre = C(sombre ? 0x8D7D66 : 0xA0937D);
        }

        // ---- polices embarquees (Barlow, licence OFL)
        [DllImport("gdi32.dll")]
        static extern IntPtr AddFontMemResourceEx(IntPtr data, uint size, IntPtr reserved, out uint count);
        // une collection par famille : GDI+ ignore « Barlow Condensed » si « Barlow » est dans la meme
        static readonly PrivateFontCollection normales = new PrivateFontCollection(), demi = new PrivateFontCollection(), titres = new PrivateFontCollection();
        static FontFamily texte, titre, bouton;
        static Image logo, logoNuit;
        public static Image Logo { get { return Theme.Sombre ? (logoNuit ?? logo) : logo; } }

        static byte[] Lire(string nom)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nom))
            {
                if (s == null) return null;
                var b = new byte[s.Length];
                int n = 0, lu;
                while (n < b.Length && (lu = s.Read(b, n, b.Length - n)) > 0) n += lu;
                return b;
            }
        }

        public static void Charger()
        {
            foreach (var nom in new[] { "Barlow-Regular.ttf", "Barlow-Bold.ttf", "BarlowCondensed-SemiBold.ttf", "BarlowCondensed-Bold.ttf" })
                try
                {
                    var b = Lire(nom);
                    if (b == null) continue;
                    IntPtr p = Marshal.AllocCoTaskMem(b.Length);   // doit rester valide tant que la police sert
                    Marshal.Copy(b, 0, p, b.Length);
                    var c = nom.StartsWith("Barlow-") ? normales : (nom.Contains("SemiBold") ? demi : titres);
                    c.AddMemoryFont(p, b.Length);
                    uint n; AddFontMemResourceEx(p, (uint)b.Length, IntPtr.Zero, out n);   // pour les libelles dessines par GDI
                }
                catch { }
            if (normales.Families.Length > 0) texte = normales.Families[0];
            if (titres.Families.Length > 0) titre = titres.Families[0];
            if (demi.Families.Length > 0) bouton = demi.Families[0];
            try { var l = Lire("zourit.png"); if (l != null) { logo = Image.FromStream(new MemoryStream(l)); logoNuit = Nuit(logo); } } catch { }
        }

        // Logo pour fond sombre : l'encre devient blanc ocre, les yeux passent a l'encre, la lave garde sa couleur
        static Image Nuit(Image jour)
        {
            var b = new Bitmap(jour);
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                {
                    Color c = b.GetPixel(x, y);
                    if (c.A == 0) continue;
                    // v : clarte (les yeux blancs passent a l'encre) ; t : couleur (la lave reste)
                    int max = Math.Max(c.R, Math.Max(c.G, c.B)), min = Math.Min(c.R, Math.Min(c.G, c.B));
                    float v = max / 255f, t = Math.Min(1f, (max - min) / 90f), u = 1 - t;
                    b.SetPixel(x, y, Color.FromArgb(c.A, (int)(c.R * t + (240 - 207 * v) * u), (int)(c.G * t + (230 - 202 * v) * u), (int)(c.B * t + (210 - 187 * v) * u)));
                }
            return b;
        }

        static Font Creer(FontFamily f, string secours, float taille, FontStyle st)
        {
            if (f != null && f.IsStyleAvailable(st)) return new Font(f, taille, st, GraphicsUnit.Point);
            return new Font(secours, taille, st, GraphicsUnit.Point);
        }
        public static Font Texte(float taille, FontStyle st) { return Creer(texte, "Segoe UI", taille * 1.04f, st); }
        public static Font Titre(float taille) { return Creer(titre, "Segoe UI", taille, FontStyle.Bold); }
        public static Font Bouton(float taille) { return Creer(bouton, "Segoe UI Semibold", taille, FontStyle.Regular); }

        // ---- panneau de bois : bords scies, pointe a droite (ou bout droit)
        static readonly float[] Gauche = { 0.3f, 41, 2, 28, 0, 20, 2.4f, 12, 0.6f, 4.5f, 4, 3 };
        public static GraphicsPath Planche(RectangleF r, bool pointe)
        {
            float s = r.Height / 44f, y = r.Y, d = r.Right;
            var p = new List<PointF>();
            for (int i = 0; i < Gauche.Length; i += 2) p.Add(new PointF(r.X + Gauche[i] * s, y + Gauche[i + 1] * s));
            float bout = pointe ? 25 * s : 4 * s;
            float w = Math.Max(0, r.Width - 8 * s - bout);
            float[] haut = { 0.18f, 1.8f, 0.42f, 3.6f, 0.63f, 1.7f, 0.84f, 3.4f };
            for (int i = 0; i < haut.Length; i += 2) p.Add(new PointF(r.X + 6 * s + w * haut[i], y + haut[i + 1] * s));
            if (pointe)
            {
                p.Add(new PointF(d - 19 * s, y + 3 * s)); p.Add(new PointF(d - 9 * s, y + 13 * s));
                p.Add(new PointF(d - 0.6f * s, y + 21 * s)); p.Add(new PointF(d - s, y + 24 * s));
                p.Add(new PointF(d - 11 * s, y + 34.5f * s)); p.Add(new PointF(d - 18 * s, y + 41.5f * s));
            }
            else
            {
                p.Add(new PointF(d - 3 * s, y + 3.2f * s)); p.Add(new PointF(d - 0.6f * s, y + 10 * s));
                p.Add(new PointF(d - 2.6f * s, y + 19 * s)); p.Add(new PointF(d - 0.4f * s, y + 28 * s));
                p.Add(new PointF(d - 1.8f * s, y + 35 * s)); p.Add(new PointF(d - 3 * s, y + 41 * s));
            }
            float[] bas = { 0.8f, 42.2f, 0.58f, 40.4f, 0.36f, 41.9f, 0.14f, 40.6f };
            for (int i = 0; i < bas.Length; i += 2) p.Add(new PointF(r.X + 6 * s + w * bas[i], y + bas[i + 1] * s));
            var g = new GraphicsPath();
            g.AddPolygon(p.ToArray());
            return g;
        }

        static Color Foncer(Color c, float f) { return Color.FromArgb(c.A, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f)); }

        static void Remplir(Graphics g, RectangleF r, Color bois, Color? bout, float f, bool grain)
        {
            using (var path = Planche(r, bout.HasValue))
            {
                using (var b = new SolidBrush(Foncer(bois, f))) g.FillPath(b, path);
                var etat = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                float s = r.Height / 44f;
                if (grain)
                    using (var p = new Pen(Color.FromArgb(34, 42, 33, 26), Math.Max(1f, s)))
                    {
                        g.DrawBezier(p, r.X, r.Y + 8 * s, r.X + r.Width * 0.3f, r.Y + 6 * s, r.X + r.Width * 0.6f, r.Y + 10 * s, r.Right, r.Y + 8 * s);
                        g.DrawBezier(p, r.X + r.Width * 0.12f, r.Y + 37.5f * s, r.X + r.Width * 0.4f, r.Y + 39 * s, r.X + r.Width * 0.6f, r.Y + 36 * s, r.X + r.Width * 0.9f, r.Y + 38 * s);
                    }
                g.Restore(etat);
                if (bout.HasValue)
                {
                    float x = r.Right - 32 * s;
                    etat = g.Save();
                    using (var coin = new GraphicsPath())
                    {
                        coin.AddPolygon(new[] { new PointF(x + 6 * s, r.Y - 1), new PointF(r.Right + 2, r.Y - 1), new PointF(r.Right + 2, r.Bottom + 1), new PointF(x - 2 * s, r.Bottom + 1) });
                        g.SetClip(coin, CombineMode.Intersect);
                        using (var b = new SolidBrush(Foncer(bout.Value, f))) g.FillPath(b, path);
                    }
                    g.Restore(etat);
                }
            }
        }

        // Panneau complet. relief = epaisseur visible dessous (0 : a plat)
        public static void Panneau(Graphics g, RectangleF r, Color bois, Color? bout, float relief, bool enfonce)
        {
            if (relief > 0)
            {
                float reste = enfonce ? Math.Max(1f, relief / 3f) : relief;
                var bas = new RectangleF(r.X, r.Y + relief, r.Width, r.Height - relief);
                var haut = new RectangleF(r.X, r.Y + relief - reste, r.Width, r.Height - relief);
                Remplir(g, bas, bois, bout, 0.66f, false);
                Remplir(g, haut, bois, bout, 1f, true);
            }
            else Remplir(g, r, bois, bout, 1f, true);
        }

        // Pastille d'etat : un symbole centre dans un disque clair. Le « i » est dessine nu, car celui de la police a deja son cercle.
        public static void Pastille(Graphics g, string glyphe, Color c, float cx, float cy, float d)
        {
            using (var b = new SolidBrush(Color.FromArgb(Theme.Sombre ? 56 : 40, c))) g.FillEllipse(b, cx - d / 2, cy - d / 2, d, d);
            using (var b = new SolidBrush(c))
            {
                if (glyphe == Theme.GInfo)
                {
                    float u = d / 26f;
                    g.FillEllipse(b, cx - 1.7f * u, cy - 7.4f * u, 3.4f * u, 3.4f * u);
                    g.FillRectangle(b, cx - 1.3f * u, cy - 2.2f * u, 2.6f * u, 9.2f * u);
                    return;
                }
                using (var p = new GraphicsPath())
                using (var f = new FontFamily(Theme.IconFontName))
                {
                    p.AddString(glyphe, f, 0, d * 0.56f, PointF.Empty, StringFormat.GenericTypographic);
                    var r = p.GetBounds();
                    using (var m = new Matrix()) { m.Translate(cx - r.X - r.Width / 2, cy - r.Y - r.Height / 2); p.Transform(m); }
                    g.FillPath(b, p);
                }
            }
        }

        // Barre de comparaison : une planche pleine couleur
        public static void Barre(Graphics g, Color c, float x, float y, float w, float h)
        {
            if (w < 1) return;
            using (var b = new SolidBrush(c))
                if (w < h * 0.8f) g.FillRectangle(b, x, y, w, h);
                else using (var p = Planche(new RectangleF(x, y - h * 0.05f, w, h * 1.1f), true)) g.FillPath(b, p);
        }

        // Trait de pinceau horizontal, effile a droite
        public static void Trait(Graphics g, Color c, float x, float y, float w, float h)
        {
            float a = w / 300f, b = h / 9f;
            Func<float, float, PointF> P = (px, py) => new PointF(x + px * a, y + py * b);
            using (var p = new GraphicsPath())
            {
                p.AddBezier(P(0, 5.2f), P(8, 2.6f), P(22, 1.6f), P(40, 1.9f));
                p.AddBezier(P(40, 1.9f), P(90, 2.6f), P(150, 1.2f), P(210, 2.1f));
                p.AddBezier(P(210, 2.1f), P(250, 2.7f), P(280, 2.4f), P(300, 3.4f));
                p.AddBezier(P(300, 3.4f), P(285, 4.3f), P(262, 4.9f), P(240, 5.1f));
                p.AddBezier(P(240, 5.1f), P(190, 5.9f), P(120, 5.4f), P(70, 6.3f));
                p.AddBezier(P(70, 6.3f), P(40, 6.8f), P(14, 7.6f), P(3, 7.2f));
                p.CloseFigure();
                using (var br = new SolidBrush(c)) g.FillPath(br, p);
            }
        }

        // Frise de lambrequin, collee sous le bandeau
        public static void Lambrequin(Graphics g, Color c, float x, float y, float w, float h)
        {
            float s = h / 22f, pas = 28 * s;
            using (var br = new SolidBrush(c))
                for (float X = x; X < x + w; X += pas)
                    using (var p = new GraphicsPath(FillMode.Alternate))
                    {
                        float o = X, q = y;
                        Func<float, float, PointF> P = (px, py) => new PointF(o + px * s, q + py * s);
                        p.AddLine(P(0, -0.6f), P(28.3f, -0.6f)); p.AddLine(P(28.3f, -0.6f), P(28.3f, 8));
                        p.AddBezier(P(28, 8), P(25, 8), P(23, 10), P(22, 13));
                        p.AddBezier(P(22, 13), P(21, 17), P(18, 18), P(14, 22));
                        p.AddBezier(P(14, 22), P(10, 18), P(7, 17), P(6, 13));
                        p.AddBezier(P(6, 13), P(5, 10), P(3, 8), P(0, 8));
                        p.CloseFigure();
                        p.AddEllipse(o + 11 * s, q + 6.5f * s, 6 * s, 6 * s);
                        p.AddPolygon(new[] { P(14, 14), P(12.2f, 16), P(14, 18), P(15.8f, 16) });
                        g.FillPath(br, p);
                    }
        }
    }

    // Bandeau du haut : toit de couleur claire, logo et frise
    class Bandeau : Canvas
    {
        public float Frise = 14;
        public Bandeau() { BackColor = Patte.Toit; }
        protected override void OnPaintBackground(System.Windows.Forms.PaintEventArgs e) { }
        protected override void OnPaint(System.Windows.Forms.PaintEventArgs e)
        {
            var g = e.Graphics;
            float k = g.DpiX / 96f, f = Frise * k;
            g.Clear(Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Patte.Toit)) g.FillRectangle(b, 0, 0, Width, Height - f);
            Patte.Lambrequin(g, Patte.Toit, 0, Height - f, Width, f);
            if (Patte.Logo != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float c = 48 * k;
                g.DrawImage(Patte.Logo, 14 * k, 2 * k, c, c);
            }
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var t = Patte.Titre(18f)) using (var b = new SolidBrush(Theme.Fg)) g.DrawString("Wi-Fi Antennes", t, b, 64 * k, 9 * k);
        }
    }
}
