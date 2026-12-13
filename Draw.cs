using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GlassControls
{
    // Drawing toolkit: one font cache, one rounded-rect implementation,
    // one glass recipe, hand-drawn vector icons.
    static class Ui
    {
        public static float Scale = 1f;

        static readonly Dictionary<string, Font> Fonts = new Dictionary<string, Font>();
        static readonly Dictionary<string, FontFamily> Families = new Dictionary<string, FontFamily>();
        static readonly StringFormat Center = new StringFormat();
        static readonly StringFormat Right = new StringFormat();
        static readonly PrivateFontCollection Brand = new PrivateFontCollection();
        static readonly bool HasBrand;

        static Ui()
        {
            Center.Alignment = StringAlignment.Center;
            Center.LineAlignment = StringAlignment.Center;
            Right.Alignment = StringAlignment.Far;
            Right.LineAlignment = StringAlignment.Center;

            HasBrand = LoadBrand();
        }

        static bool LoadBrand()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("FredokaOne"))
                {
                    if (s == null) return false;
                    byte[] data = new byte[s.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int n = s.Read(data, read, data.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    if (read < data.Length) return false;
                    IntPtr mem = Marshal.AllocCoTaskMem(data.Length);
                    try
                    {
                        Marshal.Copy(data, 0, mem, data.Length);
                        Brand.AddMemoryFont(mem, data.Length);
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(mem);
                    }
                }
            }
            catch { return false; }

            if (Brand.Families.Length == 0) return false;

            FontFamily regular = null, medium = null, semi = null;
            foreach (FontFamily ff in Brand.Families)
            {
                string n = ff.Name;
                if (regular == null && string.Equals(n, "Fredoka", StringComparison.OrdinalIgnoreCase)) regular = ff;
                if (medium == null && n.IndexOf("Medium", StringComparison.OrdinalIgnoreCase) >= 0) medium = ff;
                if (semi == null && n.IndexOf("SemiBold", StringComparison.OrdinalIgnoreCase) >= 0) semi = ff;
            }
            if (regular == null) regular = Brand.Families[0];
            if (medium == null) medium = regular;
            if (semi == null) semi = regular;

            Families["Fredoka"] = regular;
            Families["Fredoka Medium"] = medium;
            Families["Fredoka SemiBold"] = semi;
            return true;
        }

        public static Font Reg(float px)
        {
            return Get("Fredoka", px, FontStyle.Regular);
        }

        public static Font Semi(float px)
        {
            return Get("Fredoka Medium", px, FontStyle.Regular);
        }

        public static Font Bold(float px)
        {
            return Get("Fredoka SemiBold", px, FontStyle.Regular);
        }

        // Script fallback: Fredoka has no CJK / Cyrillic / Arabic coverage, so
        // strings that need it are drawn with the platform UI face instead.
        public static Font Pick(Font font, string text)
        {
            if (string.IsNullOrEmpty(text) || HasScript(text) == null) return font;
            return Get(HasScript(text), (float)Math.Round(font.Size), font.Style);
        }

        static string HasScript(string text)
        {
            bool kana = false, han = false, hangul = false, arabic = false, cyrillic = false;
            for (int i = 0; i < text.Length; i++)
            {
                int c = text[i];
                if ((c >= 0x3040 && c <= 0x30FF) || (c >= 0x31F0 && c <= 0x31FF) || (c >= 0xFF66 && c <= 0xFF9F)) kana = true;
                else if (c >= 0x4E00 && c <= 0x9FFF) han = true;
                else if ((c >= 0xAC00 && c <= 0xD7AF) || (c >= 0x1100 && c <= 0x11FF) || (c >= 0x3130 && c <= 0x318F)) hangul = true;
                else if ((c >= 0x0600 && c <= 0x06FF) || (c >= 0x0750 && c <= 0x077F) || (c >= 0xFB50 && c <= 0xFDFF) || (c >= 0xFE70 && c <= 0xFEFF)) arabic = true;
                else if (c >= 0x0400 && c <= 0x04FF) cyrillic = true;
            }
            if (kana) return "Yu Gothic UI";
            if (hangul) return "Malgun Gothic";
            if (han) return "Microsoft YaHei UI";
            if (arabic) return "Segoe UI";
            if (cyrillic) return "Segoe UI";
            return null;
        }

        static Font Get(string family, float px, FontStyle style)
        {
            string key = family + "|" + px.ToString("0.##") + "|" + (int)style;
            Font f;
            if (Fonts.TryGetValue(key, out f)) return f;
            FontFamily ff;
            try
            {
                if (Families.TryGetValue(family, out ff)) f = new Font(ff, px, style, GraphicsUnit.Pixel);
                else f = new Font(family, px, style, GraphicsUnit.Pixel);
            }
            catch { f = new Font("Segoe UI", px, style, GraphicsUnit.Pixel); }
            Fonts[key] = f;
            return f;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float max = Math.Min(r.Width, r.Height) * 0.5f;
            if (radius > max) radius = max;
            if (radius <= 0.5f)
            {
                p.AddRectangle(r);
                return p;
            }
            float d = radius * 2f;
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color color)
        {
            if (color.A == 0 || r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, RectangleF r, float radius, Color color, float width)
        {
            if (color.A == 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(color, width))
                g.DrawPath(pen, p);
        }

        public static void Shadow(Graphics g, RectangleF r, float radius, float alpha)
        {
            for (int i = 3; i >= 1; i--)
            {
                float grow = i * 3.0f;
                RectangleF rr = new RectangleF(r.X - grow, r.Y - grow + 3f, r.Width + grow * 2f, r.Height + grow * 2f);
                FillRound(g, rr, radius + grow, Color.FromArgb((int)(10f * alpha), 0, 0, 0));
            }
        }

        public static void Glass(Graphics g, RectangleF r, float radius, float alpha)
        {
            Shadow(g, r, radius, alpha);

            using (GraphicsPath p = Round(r, radius))
            {
                using (SolidBrush dark = new SolidBrush(Color.FromArgb((int)(126f * alpha), 9, 12, 18)))
                    g.FillPath(dark, p);

                if (r.Width > 4 && r.Height > 4)
                {
                    RectangleF inner = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
                    using (LinearGradientBrush sheen = new LinearGradientBrush(inner,
                        Color.FromArgb((int)(30f * alpha), 255, 255, 255),
                        Color.FromArgb((int)(6f * alpha), 255, 255, 255), 90f))
                    {
                        g.FillPath(sheen, p);
                    }
                }
            }

            StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), radius,
                Color.FromArgb((int)(32f * alpha), 255, 255, 255), 1f);

            using (Pen pen = new Pen(Color.FromArgb((int)(26f * alpha), 255, 255, 255), 1f))
            {
                float inset = radius * 0.65f;
                if (r.Width > inset * 2f)
                    g.DrawLine(pen, r.X + inset, r.Y + 1.4f, r.Right - inset, r.Y + 1.4f);
            }
        }

        public static void Text(Graphics g, string text, Font font, Color color, float x, float y, float alpha)
        {
            if (alpha <= 0.002f || string.IsNullOrEmpty(text)) return;
            string t = Loc.Tr(text);
            using (SolidBrush b = new SolidBrush(Anim.Alpha(color, alpha)))
                g.DrawString(t, Pick(font, t), b, x, y);
        }

        public static void TextCenter(Graphics g, string text, Font font, Color color, RectangleF r, float alpha)
        {
            if (alpha <= 0.002f || string.IsNullOrEmpty(text)) return;
            string t = Loc.Tr(text);
            using (SolidBrush b = new SolidBrush(Anim.Alpha(color, alpha)))
                g.DrawString(t, Pick(font, t), b, r, Center);
        }

        public static void TextRight(Graphics g, string text, Font font, Color color, float right, float y, float alpha)
        {
            if (alpha <= 0.002f || string.IsNullOrEmpty(text)) return;
            string t = Loc.Tr(text);
            Font f = Pick(font, t);
            float w = g.MeasureString(t, f).Width;
            using (SolidBrush b = new SolidBrush(Anim.Alpha(color, alpha)))
                g.DrawString(t, f, b, right - w, y);
        }

        public static void TextSpaced(Graphics g, string text, Font font, Color color, float x, float y, float spacing, float alpha)
        {
            if (alpha <= 0.002f || string.IsNullOrEmpty(text)) return;
            string t = Loc.Tr(text);
            Font f = Pick(font, t);
            using (SolidBrush b = new SolidBrush(Anim.Alpha(color, alpha)))
            {
                if (IsRtl(t))
                {
                    // Arabic/Hebrew shaping breaks when drawn one glyph at a time;
                    // hand the whole run to GDI+ with RTL layout instead.
                    float w = g.MeasureString(t, f).Width;
                    using (StringFormat sf = new StringFormat(StringFormatFlags.DirectionRightToLeft))
                        g.DrawString(t, f, b, new RectangleF(x, y, w + 2f, f.Height + 8f), sf);
                    return;
                }
                float cx = x;
                for (int i = 0; i < t.Length; i++)
                {
                    string ch = t.Substring(i, 1);
                    Font cf = Pick(font, ch);
                    g.DrawString(ch, cf, b, cx, y);
                    cx += g.MeasureString(ch, cf).Width + spacing;
                }
            }
        }

        static bool IsRtl(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= '\u0590' && c <= '\u05FF') || (c >= '\u0600' && c <= '\u06FF') ||
                    (c >= '\u0750' && c <= '\u077F') || (c >= '\uFB50' && c <= '\uFDFF') ||
                    (c >= '\uFE70' && c <= '\uFEFF'))
                    return true;
            }
            return false;
        }

        public static float Width(Graphics g, string text, Font font)
        {
            string t = Loc.Tr(text);
            return g.MeasureString(t, Pick(font, t)).Width;
        }

        public static float Height(Graphics g, string text, Font font)
        {
            string t = Loc.Tr(text);
            return g.MeasureString(t, Pick(font, t)).Height;
        }

        public static string Ellipsize(Graphics g, string text, Font font, float maxWidth)
        {
            if (text == null) return "";
            text = Loc.Tr(text);
            Font f = Pick(font, text);
            if (g.MeasureString(text, f).Width <= maxWidth) return Loc.Raw(text);
            string ell = "…";
            int lo = 0;
            int hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                string candidate = text.Substring(0, mid).TrimEnd() + ell;
                if (g.MeasureString(candidate, f).Width <= maxWidth) lo = mid;
                else hi = mid - 1;
            }
            if (lo <= 0) return ell;
            return Loc.Raw(text.Substring(0, lo).TrimEnd() + ell);
        }

        public static void Dot(Graphics g, float x, float y, float r, Color color, float alpha)
        {
            if (alpha <= 0.002f) return;
            using (SolidBrush b = new SolidBrush(Anim.Alpha(color, alpha)))
                g.FillEllipse(b, x - r, y - r, r * 2f, r * 2f);
        }

        public static void GlowDot(Graphics g, float x, float y, float r, Color color, float alpha, float pulse)
        {
            using (SolidBrush b = new SolidBrush(Anim.Alpha(color, 0.12f * alpha * pulse)))
                g.FillEllipse(b, x - r * 3.2f, y - r * 3.2f, r * 6.4f, r * 6.4f);
            using (SolidBrush b = new SolidBrush(Anim.Alpha(color, 0.2f * alpha * pulse)))
                g.FillEllipse(b, x - r * 2f, y - r * 2f, r * 4f, r * 4f);
            Dot(g, x, y, r, color, alpha);
        }
    }

    // Vector icons. Everything is stroke-drawn at any size, no glyph fonts,
    // no bitmap assets, so they stay crisp on every DPI.
    static class Icons
    {
        public static void Draw(Graphics g, string name, RectangleF r, Color color, float alpha)
        {
            if (alpha <= 0.002f) return;
            Color c = Anim.Alpha(color, alpha);
            float u = Math.Min(r.Width, r.Height);
            float x = r.X;
            float y = r.Y;
            using (Pen p = new Pen(c, Math.Max(1f, u * 0.075f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                using (SolidBrush b = new SolidBrush(c))
                {
                    switch (name)
                    {
                        case "key":
                            {
                                float cx = x + u * 0.34f, cy = y + u * 0.5f, rad = u * 0.18f;
                                g.DrawEllipse(p, cx - rad, cy - rad, rad * 2f, rad * 2f);
                                g.DrawLine(p, cx + rad, cy, x + u * 0.84f, cy);
                                g.DrawLine(p, x + u * 0.76f, cy, x + u * 0.76f, cy + u * 0.18f);
                                g.DrawLine(p, x + u * 0.86f, cy, x + u * 0.86f, cy + u * 0.12f);
                                break;
                            }
                        case "move":
                            {
                                float cx = x + u * 0.5f, cy = y + u * 0.5f;
                                g.DrawLine(p, cx, y + u * 0.12f, cx, y + u * 0.88f);
                                g.DrawLine(p, x + u * 0.12f, cy, x + u * 0.88f, cy);
                                g.DrawLine(p, cx, y + u * 0.12f, cx - u * 0.1f, y + u * 0.25f);
                                g.DrawLine(p, cx, y + u * 0.12f, cx + u * 0.1f, y + u * 0.25f);
                                g.DrawLine(p, cx, y + u * 0.88f, cx - u * 0.1f, y + u * 0.75f);
                                g.DrawLine(p, cx, y + u * 0.88f, cx + u * 0.1f, y + u * 0.75f);
                                g.DrawLine(p, x + u * 0.12f, cy, x + u * 0.25f, cy - u * 0.1f);
                                g.DrawLine(p, x + u * 0.12f, cy, x + u * 0.25f, cy + u * 0.1f);
                                g.DrawLine(p, x + u * 0.88f, cy, x + u * 0.75f, cy - u * 0.1f);
                                g.DrawLine(p, x + u * 0.88f, cy, x + u * 0.75f, cy + u * 0.1f);
                                break;
                            }
                        case "bolt":
                            {
                                PointF[] poly = new PointF[]
                                {
                                    new PointF(x + u * 0.55f, y + u * 0.1f),
                                    new PointF(x + u * 0.28f, y + u * 0.54f),
                                    new PointF(x + u * 0.47f, y + u * 0.54f),
                                    new PointF(x + u * 0.42f, y + u * 0.9f),
                                    new PointF(x + u * 0.72f, y + u * 0.42f),
                                    new PointF(x + u * 0.52f, y + u * 0.42f)
                                };
                                g.FillPolygon(b, poly);
                                break;
                            }
                        case "camera":
                            {
                                RectangleF body = new RectangleF(x + u * 0.1f, y + u * 0.3f, u * 0.8f, u * 0.5f);
                                using (GraphicsPath path = Ui.Round(body, u * 0.12f))
                                    g.DrawPath(p, path);
                                g.DrawEllipse(p, x + u * 0.37f, y + u * 0.42f, u * 0.26f, u * 0.26f);
                                g.DrawLine(p, x + u * 0.32f, y + u * 0.3f, x + u * 0.37f, y + u * 0.2f);
                                g.DrawLine(p, x + u * 0.37f, y + u * 0.2f, x + u * 0.55f, y + u * 0.2f);
                                break;
                            }
                        case "pencil":
                            {
                                g.DrawLine(p, x + u * 0.25f, y + u * 0.76f, x + u * 0.7f, y + u * 0.26f);
                                g.DrawLine(p, x + u * 0.33f, y + u * 0.84f, x + u * 0.78f, y + u * 0.34f);
                                g.DrawLine(p, x + u * 0.2f, y + u * 0.82f, x + u * 0.33f, y + u * 0.84f);
                                g.DrawLine(p, x + u * 0.7f, y + u * 0.26f, x + u * 0.82f, y + u * 0.38f);
                                g.DrawLine(p, x + u * 0.78f, y + u * 0.34f, x + u * 0.82f, y + u * 0.38f);
                                break;
                            }
                        case "copy":
                            {
                                RectangleF a = new RectangleF(x + u * 0.32f, y + u * 0.18f, u * 0.48f, u * 0.48f);
                                RectangleF d = new RectangleF(x + u * 0.18f, y + u * 0.32f, u * 0.48f, u * 0.48f);
                                using (GraphicsPath pa = Ui.Round(a, u * 0.1f)) g.DrawPath(p, pa);
                                using (GraphicsPath pd = Ui.Round(d, u * 0.1f)) g.DrawPath(p, pd);
                                break;
                            }
                        case "trash":
                            {
                                g.DrawLine(p, x + u * 0.22f, y + u * 0.3f, x + u * 0.78f, y + u * 0.3f);
                                g.DrawLine(p, x + u * 0.38f, y + u * 0.3f, x + u * 0.4f, y + u * 0.2f);
                                g.DrawLine(p, x + u * 0.4f, y + u * 0.2f, x + u * 0.6f, y + u * 0.2f);
                                g.DrawLine(p, x + u * 0.6f, y + u * 0.2f, x + u * 0.62f, y + u * 0.3f);
                                g.DrawLine(p, x + u * 0.3f, y + u * 0.38f, x + u * 0.34f, y + u * 0.82f);
                                g.DrawLine(p, x + u * 0.7f, y + u * 0.38f, x + u * 0.66f, y + u * 0.82f);
                                g.DrawLine(p, x + u * 0.34f, y + u * 0.82f, x + u * 0.66f, y + u * 0.82f);
                                break;
                            }
                        case "plus":
                            g.DrawLine(p, x + u * 0.5f, y + u * 0.25f, x + u * 0.5f, y + u * 0.75f);
                            g.DrawLine(p, x + u * 0.25f, y + u * 0.5f, x + u * 0.75f, y + u * 0.5f);
                            break;
                        case "minus":
                            g.DrawLine(p, x + u * 0.25f, y + u * 0.5f, x + u * 0.75f, y + u * 0.5f);
                            break;
                        case "close":
                            g.DrawLine(p, x + u * 0.3f, y + u * 0.3f, x + u * 0.7f, y + u * 0.7f);
                            g.DrawLine(p, x + u * 0.7f, y + u * 0.3f, x + u * 0.3f, y + u * 0.7f);
                            break;
                        case "check":
                            g.DrawLine(p, x + u * 0.22f, y + u * 0.52f, x + u * 0.43f, y + u * 0.72f);
                            g.DrawLine(p, x + u * 0.43f, y + u * 0.72f, x + u * 0.79f, y + u * 0.3f);
                            break;
                        case "spark":
                            {
                                PointF[] poly = new PointF[]
                                {
                                    new PointF(x + u * 0.5f, y + u * 0.08f),
                                    new PointF(x + u * 0.59f, y + u * 0.41f),
                                    new PointF(x + u * 0.92f, y + u * 0.5f),
                                    new PointF(x + u * 0.59f, y + u * 0.59f),
                                    new PointF(x + u * 0.5f, y + u * 0.92f),
                                    new PointF(x + u * 0.41f, y + u * 0.59f),
                                    new PointF(x + u * 0.08f, y + u * 0.5f),
                                    new PointF(x + u * 0.41f, y + u * 0.41f)
                                };
                                g.FillPolygon(b, poly);
                                break;
                            }
                        case "arrowRight":
                            g.DrawLine(p, x + u * 0.35f, y + u * 0.5f, x + u * 0.7f, y + u * 0.5f);
                            g.DrawLine(p, x + u * 0.55f, y + u * 0.35f, x + u * 0.7f, y + u * 0.5f);
                            g.DrawLine(p, x + u * 0.55f, y + u * 0.65f, x + u * 0.7f, y + u * 0.5f);
                            break;
                        case "info":
                            g.DrawEllipse(p, x + u * 0.15f, y + u * 0.15f, u * 0.7f, u * 0.7f);
                            g.DrawLine(p, x + u * 0.5f, y + u * 0.44f, x + u * 0.5f, y + u * 0.65f);
                            Ui.Dot(g, x + u * 0.5f, y + u * 0.34f, u * 0.035f, c, alpha);
                            break;
                        case "globe":
                            {
                                float cx = x + u * 0.5f, cy = y + u * 0.5f;
                                float rad = u * 0.36f;
                                g.DrawEllipse(p, cx - rad, cy - rad, rad * 2f, rad * 2f);
                                g.DrawEllipse(p, cx - rad * 0.45f, cy - rad, rad * 0.9f, rad * 2f);
                                g.DrawLine(p, cx, cy - rad, cx, cy + rad);
                                g.DrawLine(p, x + u * 0.14f, cy, x + u * 0.86f, cy);
                                break;
                            }
                        case "roblox":
                            {
                                // Tilted rounded square with the offset square hole.
                                GraphicsState st = g.Save();
                                g.TranslateTransform(x + u * 0.5f, y + u * 0.5f);
                                g.RotateTransform(-12f);
                                RectangleF body = new RectangleF(-u * 0.42f, -u * 0.42f, u * 0.84f, u * 0.84f);
                                RectangleF hole = new RectangleF(-u * 0.16f, -u * 0.16f, u * 0.32f, u * 0.32f);
                                using (GraphicsPath bp = Ui.Round(body, u * 0.14f))
                                using (GraphicsPath hp = Ui.Round(hole, u * 0.05f))
                                using (Region hr = new Region(hp))
                                {
                                    g.SetClip(bp, CombineMode.Replace);
                                    g.ExcludeClip(hr);
                                    g.FillRectangle(b, body);
                                }
                                g.Restore(st);
                                break;
                            }
                    }
                }
            }
        }
    }

    // Aurora backdrop: three pre-rendered soft blobs, composited at half
    // resolution, scaled up once. Kinetic, parallaxed, and cheap per frame.
    class Aurora
    {
        Bitmap _buffer;
        Bitmap _vignette;
        Bitmap[] _blobs;
        Color[] _colors;
        int _bw, _bh;
        float _lw, _lh;

        public void Init(float logicalWidth, float logicalHeight)
        {
            _lw = logicalWidth;
            _lh = logicalHeight;
            _bw = (int)(logicalWidth * 0.5f);
            _bh = (int)(logicalHeight * 0.5f);
            _buffer = new Bitmap(_bw, _bh, PixelFormat.Format32bppPArgb);

            _colors = new Color[]
            {
                Color.FromArgb(139, 111, 255),
                Color.FromArgb(48, 200, 232),
                Color.FromArgb(233, 104, 185)
            };
            _blobs = new Bitmap[_colors.Length];
            _blobs[0] = MakeBlob(_colors[0], 320, 210);
            _blobs[1] = MakeBlob(_colors[1], 320, 160);
            _blobs[2] = MakeBlob(_colors[2], 320, 130);

            _vignette = MakeVignette((int)logicalWidth, (int)logicalHeight);
        }

        static Bitmap MakeBlob(Color color, int size, int centerAlpha)
        {
            Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;

                RectangleF rect = new RectangleF(1f, 1f, size - 2f, size - 2f);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddEllipse(rect);
                    using (PathGradientBrush brush = new PathGradientBrush(path))
                    {
                        brush.CenterColor = Color.FromArgb(centerAlpha, color.R, color.G, color.B);
                        brush.SurroundColors = new Color[] { Color.FromArgb(0, color.R, color.G, color.B) };
                        brush.FocusScales = new PointF(0.08f, 0.08f);
                        g.FillPath(brush, path);
                    }
                }

                RectangleF inner = new RectangleF(size * 0.24f, size * 0.24f, size * 0.52f, size * 0.52f);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddEllipse(inner);
                    using (PathGradientBrush brush = new PathGradientBrush(path))
                    {
                        brush.CenterColor = Color.FromArgb(centerAlpha / 3, 255, 255, 255);
                        brush.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                        brush.FocusScales = new PointF(0.15f, 0.15f);
                        g.FillPath(brush, path);
                    }
                }
            }
            return b;
        }

        static Bitmap MakeVignette(int w, int h)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF full = new RectangleF(0, 0, w, h);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddRectangle(new RectangleF(-w * 0.35f, -h * 0.35f, w * 1.7f, h * 1.7f));
                    using (PathGradientBrush brush = new PathGradientBrush(path))
                    {
                        brush.CenterPoint = new PointF(w * 0.5f, h * 0.47f);
                        brush.CenterColor = Color.FromArgb(0, 0, 0, 0);
                        brush.SurroundColors = new Color[] { Color.FromArgb(196, 3, 4, 8) };
                        brush.FocusScales = new PointF(0.42f, 0.42f);
                        g.FillRectangle(brush, full);
                    }
                }
                using (LinearGradientBrush top = new LinearGradientBrush(
                    new RectangleF(0, 0, w, 90), Color.FromArgb(48, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90f))
                {
                    g.FillRectangle(top, 0, 0, w, 90);
                }
                using (LinearGradientBrush bottom = new LinearGradientBrush(
                    new RectangleF(0, h - 120, w, 120), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(70, 0, 0, 0), 90f))
                {
                    g.FillRectangle(bottom, 0, h - 120, w, 120);
                }
            }
            return b;
        }

        public void Draw(Graphics g, float time, float parallaxX, float parallaxY, float intensity)
        {
            float t = time;
            float ax = (float)Math.Sin(t * 0.055f) * 60f + parallaxX * 28f;
            float ay = (float)Math.Cos(t * 0.043f) * 42f + parallaxY * 20f;
            float bx = (float)Math.Cos(t * 0.037f) * 78f + parallaxX * 48f;
            float by = (float)Math.Sin(t * 0.061f) * 54f + parallaxY * 30f;
            float cx = (float)Math.Sin(t * 0.029f + 2.1f) * 110f + parallaxX * 18f;
            float cy = (float)Math.Cos(t * 0.034f + 1.2f) * 60f + parallaxY * 14f;

            using (Graphics bg = Graphics.FromImage(_buffer))
            {
                bg.Clear(Color.Transparent);
                bg.SmoothingMode = SmoothingMode.HighQuality;
                bg.InterpolationMode = InterpolationMode.HighQualityBicubic;

                DrawBlob(bg, _blobs[0], 250f + ax, 110f + ay, 610f, 0.9f);
                DrawBlob(bg, _blobs[1], 980f + bx, 540f + by, 760f, 0.75f);
                DrawBlob(bg, _blobs[2], 620f + cx, 210f + cy, 540f, 0.55f);
            }

            ImageAttributes ia = new ImageAttributes();
            ColorMatrix matrix = new ColorMatrix();
            matrix.Matrix33 = Anim.Clamp01(intensity);
            ia.SetColorMatrix(matrix);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_buffer, new Rectangle(0, 0, (int)_lw, (int)_lh), 0, 0, _bw, _bh, GraphicsUnit.Pixel, ia);
            ia.Dispose();

            if (_vignette != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(_vignette, new RectangleF(0, 0, _lw, _lh));
            }
        }

        static void DrawBlob(Graphics g, Bitmap blob, float cx, float cy, float diameter, float alpha)
        {
            float half = diameter * 0.25f; // source is half-resolution
            ImageAttributes ia = new ImageAttributes();
            ColorMatrix m = new ColorMatrix();
            m.Matrix33 = alpha;
            ia.SetColorMatrix(m);
            g.DrawImage(blob, Rectangle.Round(new RectangleF((cx - diameter * 0.5f) * 0.5f, (cy - diameter * 0.5f) * 0.5f,
                diameter * 0.5f, diameter * 0.5f)), 0, 0, blob.Width, blob.Height, GraphicsUnit.Pixel, ia);
            ia.Dispose();
        }
    }
}
