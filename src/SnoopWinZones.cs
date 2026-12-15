using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Snoop WinZones - zonas de encaixe de janelas (Snoop App's).
// Os calculos de layout (PriorityGrid, Grid, Rows, Columns, Focus e Canvas) foram
// portados do FancyZones, do projeto PowerToys da Microsoft:
// https://github.com/microsoft/PowerToys/tree/main/src/modules/fancyzones
// FancyZones / PowerToys: Copyright (c) Microsoft Corporation - licenca MIT.
// Texto da licenca: FANCYZONES-LICENCA.txt, junto do executavel.

namespace SnoopWinZones
{
    // ----------------------------------------------------------------
    // Identidade visual do Snoop App's
    // ----------------------------------------------------------------
    internal static class Brand
    {
        public const string Name = "Snoop WinZones";
        public const string Version = "1.0.14";
        public const string Author = "xSnoopx";
        public const string Repo = "xsnoopx/SnoopWinZones";
        public const string Site = "https://snoop-apps.pages.dev/";
        public const string UpdatesUrl = "https://snoop-apps.pages.dev/updates.json";
        public const string PixKey = "xsnoopx@msn.com";
        public const string Discord = "https://discord.com/users/791789988315398165";

        public static readonly Color Bg = Color.FromArgb(11, 9, 16);
        public static readonly Color BgTop = Color.FromArgb(20, 14, 34);
        public static readonly Color Card = Color.FromArgb(23, 18, 34);
        public static readonly Color CardSoft = Color.FromArgb(31, 24, 46);
        public static readonly Color Line = Color.FromArgb(52, 42, 74);
        public static readonly Color Text = Color.FromArgb(238, 234, 246);
        public static readonly Color Muted = Color.FromArgb(152, 144, 172);
        public static readonly Color Accent = Color.FromArgb(128, 40, 248);
        public static readonly Color AccentLight = Color.FromArgb(178, 132, 255);
        public static readonly Color Cyan = Color.FromArgb(77, 163, 255);
        public static readonly Color Gold = Color.FromArgb(245, 196, 81);
        public static readonly Color Green = Color.FromArgb(86, 220, 164);
        public static readonly Color Red = Color.FromArgb(240, 92, 112);

        // Liquid Glass: vidro fosco sobre o papel de parede
        public static readonly Color FrostTint = Color.FromArgb(226, 11, 8, 20);
        public static readonly Color FrostTop = Color.FromArgb(208, 24, 15, 42);
        public static readonly Color GlassTop = Color.FromArgb(46, 255, 255, 255);
        public static readonly Color GlassBottom = Color.FromArgb(12, 255, 255, 255);
        public static readonly Color GlassLineTop = Color.FromArgb(104, 255, 255, 255);
        public static readonly Color GlassLineBottom = Color.FromArgb(22, 255, 255, 255);

        private static Image _logo;

        public static Icon AppIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return SystemIcons.Application; }
        }

        public static Image Logo()
        {
            if (_logo != null) return _logo;
            try
            {
                System.IO.Stream s = typeof(Brand).Assembly.GetManifestResourceStream("SnoopWinZones.logo.png");
                if (s != null) { using (s) { _logo = Image.FromStream(s); } }
            }
            catch { }
            return _logo;
        }

        private static Image _pixQr;
        private static string _pixPayload;

        /// <summary>QR Code Pix (mesmo do site), embutido no executavel.</summary>
        public static Image PixQr()
        {
            if (_pixQr != null) return _pixQr;
            try
            {
                System.IO.Stream s = typeof(Brand).Assembly.GetManifestResourceStream("SnoopWinZones.qr-pix.png");
                if (s != null) { using (s) { _pixQr = Image.FromStream(s); } }
            }
            catch { }
            return _pixQr;
        }

        /// <summary>Pix copia e cola; cai para a chave se o arquivo nao estiver embutido.</summary>
        public static string PixPayload()
        {
            if (_pixPayload != null) return _pixPayload;
            try
            {
                System.IO.Stream s = typeof(Brand).Assembly.GetManifestResourceStream("SnoopWinZones.pix-payload.txt");
                if (s != null)
                {
                    using (s)
                    using (System.IO.StreamReader r = new System.IO.StreamReader(s))
                        _pixPayload = (r.ReadToEnd() ?? "").Trim();
                }
            }
            catch { }
            if (string.IsNullOrEmpty(_pixPayload)) _pixPayload = PixKey;
            return _pixPayload;
        }
    }

    internal static class Draw
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color c1, Color c2, float angle)
        {
            using (GraphicsPath p = Round(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, angle)) g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(c, 1f)) g.DrawPath(pen, p);
        }

        public static void Glow(Graphics g, Rectangle r, int radius, Color c, int layers)
        {
            for (int i = layers; i >= 1; i--)
            {
                int a = 10 + (layers - i) * 3;
                Rectangle rr = new Rectangle(r.X - i, r.Y - i, r.Width + i * 2, r.Height + i * 2);
                using (GraphicsPath p = Round(rr, radius + i))
                using (Pen pen = new Pen(Color.FromArgb(Math.Min(60, a), c), 1f)) g.DrawPath(pen, p);
            }
        }

        /// <summary>Captura a area da tela e devolve uma versao bem reduzida (borrada ao ser ampliada).</summary>
        public static Bitmap BlurShot(Rectangle screen, int factor)
        {
            try
            {
                if (screen.Width < 16 || screen.Height < 16) return null;
                Bitmap src = new Bitmap(screen.Width, screen.Height);
                using (Graphics g = Graphics.FromImage(src)) g.CopyFromScreen(screen.X, screen.Y, 0, 0, src.Size);
                int w = Math.Max(8, screen.Width / Math.Max(2, factor));
                int h = Math.Max(8, screen.Height / Math.Max(2, factor));
                Bitmap mid = new Bitmap(w, h);
                using (Graphics g = Graphics.FromImage(mid))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, new Rectangle(0, 0, w, h));
                }
                Bitmap blur = new Bitmap(w, h);
                using (Graphics g = Graphics.FromImage(blur))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(mid, new Rectangle(0, 0, w, h));
                }
                src.Dispose();
                mid.Dispose();
                return blur;
            }
            catch { return null; }
        }

        public static void DrawFrost(Graphics g, Bitmap shot, Rectangle area, Color tintTop, Color tintBottom)
        {
            if (shot != null)
            {
                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(shot, area);
                g.InterpolationMode = old;
            }
            else
            {
                using (SolidBrush b = new SolidBrush(tintBottom)) g.FillRectangle(b, area);
            }
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(area.X, area.Y, area.Width, Math.Max(2, area.Height + 1)), tintTop, tintBottom, 90f))
                g.FillRectangle(b, area);
        }

        public static void DrawFrostAlpha(Graphics g, Bitmap shot, Rectangle area, float alpha)
        {
            if (shot == null) return;
            InterpolationMode old = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
            {
                System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                cm.Matrix33 = alpha;
                ia.SetColorMatrix(cm);
                g.DrawImage(shot, area, 0, 0, shot.Width, shot.Height, GraphicsUnit.Pixel, ia);
            }
            g.InterpolationMode = old;
        }

        public static void Shadow(Graphics g, Rectangle r, int radius, int size, int alpha)
        {
            for (int i = size; i >= 1; i--)
            {
                int a = (int)(alpha * (1.0 - (double)i / (size + 1.0)) / 2.4);
                if (a <= 0) continue;
                Rectangle rr = new Rectangle(r.X - i, r.Y - i + 2, r.Width + i * 2, r.Height + i * 2);
                using (GraphicsPath p = Round(rr, radius + i))
                using (Pen pen = new Pen(Color.FromArgb(a, 0, 0, 0), 2.2f)) g.DrawPath(pen, p);
            }
        }

        /// <summary>Painel de vidro: sombra suave, gradiente branco translucido, fio de luz e brilho no topo.</summary>
        public static void GlassPanel(Graphics g, Rectangle r, int radius, int topAlpha, int bottomAlpha)
        {
            Shadow(g, r, radius, 12, 150);
            Rectangle grad = new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height));
            using (GraphicsPath p = Round(r, radius))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(grad, Color.FromArgb(topAlpha, 255, 255, 255), Color.FromArgb(bottomAlpha, 255, 255, 255), 90f))
                    g.FillPath(b, p);
                using (LinearGradientBrush bb = new LinearGradientBrush(grad, Brand.GlassLineTop, Brand.GlassLineBottom, 90f))
                using (Pen pen = new Pen(bb, 1.1f)) g.DrawPath(pen, p);
            }
            // brilho superior (sheen)
            Rectangle sheen = new Rectangle(r.X + radius, r.Y + 1, Math.Max(2, r.Width - radius * 2), 10);
            using (GraphicsPath sp = Round(sheen, 5))
            using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(sheen.X, sheen.Y, sheen.Width, 12), Color.FromArgb(64, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                g.FillPath(sb, sp);
        }

        /// <summary>Campo de entrada estilo vidro (mais escuro que o painel).</summary>
        public static void GlassField(Graphics g, Rectangle r, int radius, bool hot, bool accent)
        {
            Rectangle grad = new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height));
            using (GraphicsPath p = Round(r, radius))
            {
                if (accent)
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(grad, Color.FromArgb(150, 96, 40, 255), Color.FromArgb(120, 62, 20, 200), 90f))
                        g.FillPath(b, p);
                }
                else
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(grad, Color.FromArgb(26, 255, 255, 255), Color.FromArgb(10, 255, 255, 255), 90f))
                        g.FillPath(b, p);
                }
                Color line = hot || accent ? Color.FromArgb(150, Brand.AccentLight) : Color.FromArgb(46, 255, 255, 255);
                using (Pen pen = new Pen(line, 1f)) g.DrawPath(pen, p);
            }
        }

        public enum Ico { None, Close, Chevron, Plus, Minus, Monitor, Refresh, Trash, Pencil, Save }

        private static Bitmap _backCache;
        private static int _backW, _backH;

        /// <summary>Fundo do app: base indigo com manchas de cor difusas (estilo liquid glass).</summary>
        public static Bitmap Backdrop(int w, int h)
        {
            if (w < 8 || h < 8) return null;
            if (_backCache != null && _backW == w && _backH == h) return _backCache;
            try
            {
                Bitmap b = new Bitmap(w, h);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    LiquidBackdrop(g, w, h);
                }
                if (_backCache != null) _backCache.Dispose();
                _backCache = b;
                _backW = w;
                _backH = h;
                return b;
            }
            catch { return null; }
        }

        public static void LiquidBackdrop(Graphics g, int w, int h)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, w, h + 1), Color.FromArgb(42, 28, 100), Color.FromArgb(13, 10, 36), 62f))
                g.FillRectangle(bg, 0, 0, w, h);
            Blob(g, new Rectangle(-(int)(w * 0.45f), -(int)(h * 0.4f), (int)(w * 0.95f), (int)(h * 0.9f)), Color.FromArgb(170, 178, 34, 210));
            Blob(g, new Rectangle((int)(w * 0.3f), -(int)(h * 0.42f), (int)(w * 1.2f), (int)(h * 1.35f)), Color.FromArgb(235, 40, 118, 255));
            Blob(g, new Rectangle((int)(w * 0.62f), (int)(h * 0.18f), (int)(w * 0.55f), (int)(h * 0.55f)), Color.FromArgb(90, 150, 190, 255));
            Blob(g, new Rectangle(-(int)(w * 0.34f), (int)(h * 0.34f), (int)(w * 1.35f), (int)(h * 1.0f)), Color.FromArgb(190, 118, 46, 226));
            Blob(g, new Rectangle((int)(w * 0.52f), (int)(h * 0.62f), (int)(w * 0.75f), (int)(h * 0.75f)), Color.FromArgb(120, 10, 180, 216));
            Blob(g, new Rectangle((int)(w * 0.56f), -(int)(h * 0.16f), (int)(w * 0.6f), (int)(h * 0.55f)), Color.FromArgb(140, 104, 158, 255));
            // vinheta nas bordas, como numa foto desfocada
            using (GraphicsPath vp = new GraphicsPath())
            {
                vp.AddRectangle(new Rectangle(0, 0, w, h));
                using (PathGradientBrush vb = new PathGradientBrush(vp))
                {
                    vb.CenterColor = Color.FromArgb(0, 6, 4, 20);
                    vb.SurroundColors = new Color[] { Color.FromArgb(86, 6, 4, 20) };
                    vb.FocusScales = new PointF(0.6f, 0.6f);
                    g.FillPath(vb, vp);
                }
            }
            using (LinearGradientBrush sh = new LinearGradientBrush(new Rectangle(-w, -h, w * 3, h * 3), Color.FromArgb(12, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 38f))
                g.FillRectangle(sh, 0, 0, w, h);
        }

        private static void Blob(Graphics g, Rectangle r, Color c)
        {
            if (r.Width < 4 || r.Height < 4) return;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterColor = c;
                    b.SurroundColors = new Color[] { Color.FromArgb(0, c) };
                    b.FocusScales = new PointF(0.02f, 0.02f);
                    g.FillPath(b, p);
                }
            }
        }

        /// <summary>Cartao de vidro: preenchimento translucido, fio de luz na borda e brilho no canto.</summary>
        public static void GlassCard(Graphics g, Rectangle r, int radius, int alpha)
        {
            Shadow(g, new Rectangle(r.X, r.Y + 6, r.Width, r.Height), radius, 14, 46);
            using (GraphicsPath p = Round(r, radius))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height)), Color.FromArgb(alpha, 255, 255, 255), Color.FromArgb(Math.Max(8, (int)(alpha * 0.45f)), 255, 255, 255), 90f))
                    g.FillPath(b, p);
                Region old = g.Clip;
                g.SetClip(p, CombineMode.Intersect);
                using (GraphicsPath hp = new GraphicsPath())
                {
                    hp.AddEllipse(new Rectangle(r.X - r.Width / 2, r.Y - r.Height / 2, r.Width * 3 / 2, r.Height * 3 / 2));
                    using (PathGradientBrush hb = new PathGradientBrush(hp))
                    {
                        hb.CenterColor = Color.FromArgb(56, 255, 255, 255);
                        hb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillPath(hb, hp);
                    }
                }
                g.Clip = old;
                old.Dispose();
                using (LinearGradientBrush l = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height)), Color.FromArgb(200, 255, 255, 255), Color.FromArgb(58, 255, 255, 255), 90f))
                using (Pen pen = new Pen(l, 1.5f)) g.DrawPath(pen, p);
            }
        }

        public static void TextSpaced(Graphics g, string s, Font f, Color c, Rectangle r, float extra)
        {
            if (s == null) return;
            if (extra <= 0.01f)
            {
                using (StringFormat sf0 = Align(ContentAlignment.MiddleLeft)) Text(g, s, f, c, r, sf0);
                return;
            }
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Alignment = StringAlignment.Near;
                sf.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                using (SolidBrush b = new SolidBrush(c))
                {
                    float x = r.X;
                    float y = r.Y + r.Height / 2f;
                    float sp = g.MeasureString("n n", f, PointF.Empty, sf).Width - 2f * g.MeasureString("n", f, PointF.Empty, sf).Width;
                    for (int i = 0; i < s.Length; i++)
                    {
                        string ch = s.Substring(i, 1);
                        if (ch == " ") x += sp + extra;
                        else
                        {
                            g.DrawString(ch, f, b, x, y, sf);
                            x += g.MeasureString(ch, f, PointF.Empty, sf).Width + extra;
                        }
                    }
                }
            }
        }

        public static void IconDraw(Graphics g, Ico kind, Rectangle r, Color c, float sw)
        {
            if (kind == Ico.None || r.Width < 4 || r.Height < 4) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(c, sw))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                switch (kind)
                {
                    case Ico.Close:
                        g.DrawLine(pen, x + w * 0.3f, y + h * 0.3f, x + w * 0.7f, y + h * 0.7f);
                        g.DrawLine(pen, x + w * 0.7f, y + h * 0.3f, x + w * 0.3f, y + h * 0.7f);
                        break;
                    case Ico.Chevron:
                        g.DrawLine(pen, x + w * 0.24f, y + h * 0.42f, x + w * 0.5f, y + h * 0.62f);
                        g.DrawLine(pen, x + w * 0.5f, y + h * 0.62f, x + w * 0.76f, y + h * 0.42f);
                        break;
                    case Ico.Plus:
                        g.DrawLine(pen, x + w * 0.5f, y + h * 0.22f, x + w * 0.5f, y + h * 0.78f);
                        g.DrawLine(pen, x + w * 0.22f, y + h * 0.5f, x + w * 0.78f, y + h * 0.5f);
                        break;
                    case Ico.Minus:
                        g.DrawLine(pen, x + w * 0.22f, y + h * 0.5f, x + w * 0.78f, y + h * 0.5f);
                        break;
                    case Ico.Monitor:
                        {
                            Rectangle s = new Rectangle(r.X, r.Y, r.Width, (int)(h * 0.64f));
                            using (GraphicsPath p = Round(s, Math.Max(2, (int)(h * 0.16f)))) g.DrawPath(pen, p);
                            g.DrawLine(pen, x + w * 0.5f, y + h * 0.64f, x + w * 0.5f, y + h * 0.86f);
                            g.DrawLine(pen, x + w * 0.28f, y + h * 0.92f, x + w * 0.72f, y + h * 0.92f);
                        }
                        break;
                    case Ico.Refresh:
                        {
                            Rectangle s = new Rectangle(r.X, r.Y, r.Width - (int)(w * 0.12f), (int)(h * 0.82f));
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddArc(s, 70f, 265f);
                                g.DrawPath(pen, p);
                            }
                            float ax = x + w * 0.84f;
                            float ay = y + h * 0.34f;
                            using (SolidBrush b = new SolidBrush(c))
                            {
                                PointF[] tri = new PointF[] { new PointF(ax, ay - h * 0.18f), new PointF(ax, ay + h * 0.2f), new PointF(ax - w * 0.3f, ay + h * 0.03f) };
                                g.FillPolygon(b, tri);
                            }
                        }
                        break;
                    case Ico.Trash:
                        {
                            g.DrawLine(pen, x + w * 0.18f, y + h * 0.27f, x + w * 0.82f, y + h * 0.27f);
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddLine(x + w * 0.36f, y + h * 0.27f, x + w * 0.4f, y + h * 0.15f);
                                p.AddLine(x + w * 0.4f, y + h * 0.15f, x + w * 0.6f, y + h * 0.15f);
                                p.AddLine(x + w * 0.6f, y + h * 0.15f, x + w * 0.64f, y + h * 0.27f);
                                g.DrawPath(pen, p);
                            }
                            using (GraphicsPath p2 = new GraphicsPath())
                            {
                                p2.AddLine(x + w * 0.27f, y + h * 0.3f, x + w * 0.33f, y + h * 0.87f);
                                p2.AddLine(x + w * 0.33f, y + h * 0.87f, x + w * 0.67f, y + h * 0.87f);
                                p2.AddLine(x + w * 0.67f, y + h * 0.87f, x + w * 0.73f, y + h * 0.3f);
                                g.DrawPath(pen, p2);
                            }
                            g.DrawLine(pen, x + w * 0.43f, y + h * 0.43f, x + w * 0.44f, y + h * 0.74f);
                            g.DrawLine(pen, x + w * 0.57f, y + h * 0.43f, x + w * 0.56f, y + h * 0.74f);
                        }
                        break;
                    case Ico.Pencil:
                        {
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddPolygon(new PointF[] { new PointF(x + w * 0.16f, y + h * 0.84f), new PointF(x + w * 0.3f, y + h * 0.56f), new PointF(x + w * 0.66f, y + h * 0.16f), new PointF(x + w * 0.86f, y + h * 0.36f), new PointF(x + w * 0.44f, y + h * 0.72f) });
                                g.DrawPath(pen, p);
                            }
                            g.DrawLine(pen, x + w * 0.3f, y + h * 0.56f, x + w * 0.44f, y + h * 0.72f);
                        }
                        break;
                    case Ico.Save:
                        {
                            using (GraphicsPath p = Round(r, Math.Max(2, (int)(w * 0.18f)))) g.DrawPath(pen, p);
                            using (GraphicsPath p2 = new GraphicsPath())
                            {
                                p2.AddLine(x + w * 0.32f, y + h * 0.1f, x + w * 0.32f, y + h * 0.38f);
                                p2.AddLine(x + w * 0.32f, y + h * 0.38f, x + w * 0.68f, y + h * 0.38f);
                                p2.AddLine(x + w * 0.68f, y + h * 0.38f, x + w * 0.68f, y + h * 0.1f);
                                g.DrawPath(pen, p2);
                            }
                            using (GraphicsPath p3 = Round(new Rectangle(r.X + (int)(w * 0.28f), r.Y + (int)(h * 0.6f), (int)(w * 0.44f), (int)(h * 0.3f)), 2)) g.DrawPath(pen, p3);
                        }
                        break;
                }
            }
            g.SmoothingMode = old;
        }

        public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, StringFormat sf)
        {
            using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, r, sf);
        }

        public static StringFormat Align(ContentAlignment a)
        {
            StringFormat sf = new StringFormat();
            sf.LineAlignment = StringAlignment.Center;
            if (a == ContentAlignment.MiddleLeft || a == ContentAlignment.TopLeft) sf.Alignment = StringAlignment.Near;
            else if (a == ContentAlignment.MiddleRight || a == ContentAlignment.TopRight) sf.Alignment = StringAlignment.Far;
            else sf.Alignment = StringAlignment.Center;
            sf.Trimming = StringTrimming.EllipsisCharacter;
            sf.FormatFlags = StringFormatFlags.NoWrap;
            return sf;
        }
    }

    internal class SNButton : Control
    {
        public bool Accent;
        public bool Ghost;
        public Draw.Ico Icon = Draw.Ico.None;
        private bool _hover, _down;

        public Image Backing;

        /// <summary>Desenha o painel de fundo da janela (imagem estatica) atras do controle.</summary>
        private void PaintBacking(Graphics g)
        {
            if (Backing != null) g.DrawImage(Backing, new Rectangle(-Left, -Top, Backing.Width, Backing.Height));
            else using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, 0, 0, Width, Height);
        }

        public SNButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            BackColor = Brand.Bg;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 10f);
            ForeColor = Brand.Text;
            Height = 44;
        }

        private int radi(Rectangle r) { return Math.Max(16, (int)(Height * 0.6f)); }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PaintBacking(g);
            Rectangle r = new Rectangle(0, 1, Width - 1, Height - 3);
            int rad = Math.Max(10, (int)(Height * 0.32f));
            Color text = ForeColor;
            if (Accent)
            {
                Color c1 = _down ? Color.FromArgb(140, 52, 236) : (_hover ? Color.FromArgb(186, 108, 255) : Color.FromArgb(168, 88, 252));
                Color c2 = _down ? Color.FromArgb(88, 24, 186) : (_hover ? Color.FromArgb(140, 58, 246) : Color.FromArgb(116, 38, 226));
                using (GraphicsPath gp = Draw.Round(new Rectangle(r.X, r.Y + 2, r.Width, r.Height), rad))
                using (SolidBrush gb = new SolidBrush(Color.FromArgb(90, 150, 70, 255))) g.FillPath(gb, gp);
                using (GraphicsPath p = Draw.Round(r, rad))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height)), c1, c2, 90f)) g.FillPath(b, p);
                    using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height)), Color.FromArgb(190, 255, 255, 255), Color.FromArgb(40, 255, 255, 255), 90f))
                    using (Pen pen = new Pen(lb, 1.3f)) g.DrawPath(pen, p);
                }
                Rectangle sheen = new Rectangle(r.X + radi(r) / 2, r.Y + 2, Math.Max(2, r.Width - radi(r)), 3);
                using (GraphicsPath sp = Draw.Round(sheen, 2))
                using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(sheen.X, sheen.Y, sheen.Width, 6), Color.FromArgb(_hover ? 120 : 90, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillPath(sb, sp);
                text = Color.White;
            }
            else if (Ghost)
            {
                using (GraphicsPath p = Draw.Round(r, rad))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height)), Color.FromArgb(_down ? 44 : (_hover ? 40 : 26), 255, 255, 255), Color.FromArgb(_down ? 20 : (_hover ? 20 : 10), 255, 255, 255), 90f)) g.FillPath(b, p);
                    using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height)), Color.FromArgb(_hover ? 170 : 110, 255, 255, 255), Color.FromArgb(_hover ? 70 : 34, 255, 255, 255), 90f))
                    using (Pen pen = new Pen(lb, 1.3f)) g.DrawPath(pen, p);
                }
            }
            else
            {
                Draw.GlassPanel(g, r, rad, _down ? 34 : (_hover ? 44 : 24), _down ? 14 : (_hover ? 20 : 9));
                if (_hover)
                {
                    using (GraphicsPath p = Draw.Round(r, rad))
                    using (Pen pen = new Pen(Color.FromArgb(130, 255, 255, 255), 1.2f)) g.DrawPath(pen, p);
                }
            }
            // icone + texto centralizados juntos
            string txt = Text == null ? "" : Text;
            float tw = 0f;
            using (StringFormat tsf = new StringFormat(StringFormat.GenericTypographic)) tw = g.MeasureString(txt, Font, PointF.Empty, tsf).Width;
            int iconSize = (Icon != Draw.Ico.None) ? (int)(Font.Height * 1.15f) : 0;
            float gap = iconSize > 0 ? Font.Height * 0.5f : 0f;
            float total = tw + iconSize + gap;
            float sx = (Width - total) / 2f;
            if (sx < 6f) sx = 6f;
            if (iconSize > 0)
                Draw.IconDraw(g, Icon, new Rectangle((int)sx, (Height - iconSize) / 2, iconSize, iconSize), Enabled ? text : Brand.Muted, Math.Max(1.3f, iconSize / 9.5f));
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                Draw.Text(g, txt, Font, Enabled ? text : Brand.Muted, new Rectangle((int)(sx + iconSize + gap), 1, (int)tw + 4, Height - 3), sf);
            }
        }
    }

    internal class SNCombo : Control
    {

        public Image Backing;

        private void PaintBacking(Graphics g)
        {
            if (Backing != null) g.DrawImage(Backing, new Rectangle(-Left, -Top, Backing.Width, Backing.Height));
            else using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, 0, 0, Width, Height);
        }
        private readonly List<string> _items = new List<string>();
        private int _index = -1;
        private bool _hover;
        public event EventHandler SelectedIndexChanged;
        public event Action Dropped;

        public SNCombo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            BackColor = Brand.Bg;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.5f);
            ForeColor = Brand.Text;
            Height = 36;
        }

        public List<string> Items { get { return _items; } }

        public int SelectedIndex
        {
            get { return _index; }
            set { if (_index != value) { _index = value; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); } }
        }

        public string SelectedItem { get { return _index >= 0 && _index < _items.Count ? _items[_index] : null; } }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (Dropped != null) Dropped();
            ShowPopup();
        }

        private void ShowPopup()
        {
            if (_items.Count == 0) return;
            Form pop = new Form();
            pop.FormBorderStyle = FormBorderStyle.None;
            pop.StartPosition = FormStartPosition.Manual;
            pop.ShowInTaskbar = false;
            pop.BackColor = Brand.CardSoft;
            pop.TopMost = true;
            int rowH = 34;
            int h = Math.Min(320, _items.Count * rowH + 8);
            Point p = PointToScreen(new Point(0, Height + 2));
            pop.Bounds = new Rectangle(p.X, p.Y, Width, h);
            ListBox lb = new ListBox();
            lb.BorderStyle = BorderStyle.None;
            lb.DrawMode = DrawMode.OwnerDrawFixed;
            lb.ItemHeight = rowH;
            lb.BackColor = Brand.CardSoft;
            lb.ForeColor = Brand.Text;
            lb.Font = new Font("Segoe UI", 9.5f);
            lb.IntegralHeight = false;
            lb.Dock = DockStyle.Fill;
            lb.Items.AddRange(_items.ToArray());
            lb.SelectedIndex = _index;
            lb.DrawItem += new DrawItemEventHandler(delegate(object s, DrawItemEventArgs de)
            {
                bool sel = (de.State & DrawItemState.Selected) == DrawItemState.Selected;
                bool focus = (de.State & DrawItemState.Focus) == DrawItemState.Focus;
                Color bg = (sel || focus) ? Color.FromArgb(48, 37, 70) : Brand.CardSoft;
                using (SolidBrush b = new SolidBrush(bg)) de.Graphics.FillRectangle(b, de.Bounds);
                string txt = de.Index >= 0 && de.Index < lb.Items.Count ? lb.Items[de.Index].ToString() : "";
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(de.Graphics, txt, lb.Font, sel ? Brand.AccentLight : Brand.Text, new Rectangle(de.Bounds.X + 12, de.Bounds.Y, de.Bounds.Width - 12, de.Bounds.Height), sf);
            });
            lb.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                if (lb.SelectedIndex >= 0) { pop.Close(); SelectedIndex = lb.SelectedIndex; }
            });
            lb.KeyDown += new KeyEventHandler(delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter) { if (lb.SelectedIndex >= 0) { pop.Close(); SelectedIndex = lb.SelectedIndex; } }
                else if (ke.KeyCode == Keys.Escape) pop.Close();
            });
            pop.Controls.Add(lb);
            pop.Deactivate += new EventHandler(delegate(object s, EventArgs e) { pop.Close(); });
            pop.Show();
            lb.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PaintBacking(g);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int rad = Math.Max(10, (int)(Height * 0.34f));
            Draw.GlassField(g, r, rad, _hover, false);
            string txt = SelectedItem == null ? "" : SelectedItem;
            int pad = Math.Max(14, (int)(Height * 0.34f));
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, txt, Font, Brand.Text, new Rectangle(pad, 0, Width - pad - 34, Height), sf);
            int ics = Math.Max(12, (int)(Height * 0.36f));
            Draw.IconDraw(g, Draw.Ico.Chevron, new Rectangle(Width - pad - ics + 2, (Height - ics) / 2, ics, ics), Color.FromArgb(226, 236, 232, 248), Math.Max(1.4f, ics / 8f));
        }
    }

    internal class SNNum : Control
    {

        public Image Backing;

        private void PaintBacking(Graphics g)
        {
            if (Backing != null) g.DrawImage(Backing, new Rectangle(-Left, -Top, Backing.Width, Backing.Height));
            else using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, 0, 0, Width, Height);
        }
        private int _value = 3;
        private int _min = 1, _max = 99;
        private bool _hover, _plusHover, _minusHover;
        public event EventHandler ValueChanged;

        public SNNum()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            BackColor = Brand.Bg;
            Font = new Font("Segoe UI", 10f);
            Height = 36;
            Width = 92;
        }

        public int Minimum { get { return _min; } set { _min = value; } }
        public int Maximum { get { return _max; } set { _max = value; } }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < _min) v = _min;
                if (v > _max) v = _max;
                if (v != _value) { _value = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
                else { _value = v; Invalidate(); }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int side = Math.Max(32, (int)(Height * 0.82f));
            bool plus = e.X > Width - side;
            bool minus = e.X < side;
            if (plus != _plusHover || minus != _minusHover) { _plusHover = plus; _minusHover = minus; Invalidate(); }
            Cursor = (plus || minus) ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hover = false; _plusHover = _minusHover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int side = Math.Max(32, (int)(Height * 0.82f));
            if (e.X > Width - side) Value = _value + 1;
            else if (e.X < side) Value = _value - 1;
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e) { Value = _value + (e.Delta > 0 ? 1 : -1); base.OnMouseWheel(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int rad = Math.Max(10, (int)(Height * 0.34f));
            PaintBacking(g);
            Draw.GlassField(g, r, rad, _hover, false);
            int side = Math.Max(32, (int)(Height * 0.82f));
            int ics = Math.Max(12, (int)(Height * 0.3f));
            if (_minusHover) Draw.FillRound(g, new Rectangle(3, (Height - side) / 2, side, side), side / 2, Color.FromArgb(38, 255, 255, 255));
            if (_plusHover) Draw.FillRound(g, new Rectangle(Width - side - 3, (Height - side) / 2, side, side), side / 2, Color.FromArgb(38, 255, 255, 255));
            Draw.IconDraw(g, Draw.Ico.Minus, new Rectangle(3 + (side - ics) / 2, (Height - ics) / 2, ics, ics), _minusHover ? Color.White : Color.FromArgb(224, 232, 226, 246), Math.Max(1.5f, ics / 8f));
            Draw.IconDraw(g, Draw.Ico.Plus, new Rectangle(Width - side - 3 + (side - ics) / 2, (Height - ics) / 2, ics, ics), _plusHover ? Color.White : Color.FromArgb(224, 232, 226, 246), Math.Max(1.5f, ics / 8f));
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleCenter))
                Draw.Text(g, _value.ToString(), Font, Brand.Text, new Rectangle(side, 0, Width - side * 2, Height), sf);
        }
    }

    internal class SNCheck : Control
    {

        public Image Backing;

        private void PaintBacking(Graphics g)
        {
            if (Backing != null) g.DrawImage(Backing, new Rectangle(-Left, -Top, Backing.Width, Backing.Height));
            else using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, 0, 0, Width, Height);
        }
        private bool _checked;
        private bool _hover;
        public event EventHandler CheckedChanged;

        public SNCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            BackColor = Brand.Bg;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.5f);
            Height = 26;
        }

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e) { Checked = !_checked; base.OnMouseDown(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PaintBacking(g);
            int w = Math.Min(Width, 56), h = Math.Min(Height, 30);
            Rectangle track = new Rectangle((Width - w) / 2, (Height - h) / 2, w, h);
            int knob = h - 6;
            int kx = _checked ? track.Right - knob - 3 : track.X + 3;
            if (_checked)
            {
                Draw.Shadow(g, track, h / 2, 6, 150);
                using (GraphicsPath p = Draw.Round(track, h / 2))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(track.X, track.Y, track.Width, h), _hover ? Color.FromArgb(178, 104, 255) : Color.FromArgb(160, 80, 252), _hover ? Color.FromArgb(120, 44, 236) : Color.FromArgb(104, 30, 214), 90f))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(150, 255, 255, 255), 1.1f))
                using (GraphicsPath p = Draw.Round(track, h / 2)) g.DrawPath(pen, p);
            }
            else
            {
                using (GraphicsPath p = Draw.Round(track, h / 2))
                {
                    using (SolidBrush b = new SolidBrush(_hover ? Color.FromArgb(38, 255, 255, 255) : Color.FromArgb(20, 255, 255, 255))) g.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(52, 255, 255, 255), 1f)) g.DrawPath(pen, p);
                }
            }
            using (GraphicsPath sh = new GraphicsPath())
            {
                sh.AddEllipse(kx, track.Y + 4, knob, knob);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillPath(sb, sh);
            }
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, kx, track.Y + 3, knob, knob);
        }
    }

    internal class Mon
    {
        public IntPtr Handle;
        public Rectangle Bounds;
        public Rectangle Work;
        public string Device = "";
        public bool Primary;
    }

    internal static class Monitors
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
        }
        private delegate bool EnumMonProc(IntPtr h, IntPtr dc, ref RECT r, IntPtr data);
        [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, EnumMonProc cb, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFOEX mi);

        public static List<Mon> All()
        {
            List<Mon> list = new List<Mon>();
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr h, IntPtr dc, ref RECT r, IntPtr d)
            {
                MONITORINFOEX mi = new MONITORINFOEX();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
                if (GetMonitorInfo(h, ref mi))
                {
                    Mon m = new Mon();
                    m.Handle = h;
                    m.Device = mi.szDevice;
                    m.Primary = (mi.dwFlags & 1) != 0;
                    m.Bounds = Rectangle.FromLTRB(mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Right, mi.rcMonitor.Bottom);
                    m.Work = Rectangle.FromLTRB(mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Right, mi.rcWork.Bottom);
                    list.Add(m);
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }

        public static Mon FromPoint(List<Mon> all, Point p)
        {
            foreach (Mon m in all) if (m.Bounds.Contains(p)) return m;
            Mon best = all.Count > 0 ? all[0] : null;
            return best;
        }

        public static Mon FromWindow(List<Mon> all, IntPtr h)
        {
            RECT r;
            if (h != IntPtr.Zero && GetWindowRect(h, out r))
            {
                Point c = new Point((r.Left + r.Right) / 2, (r.Top + r.Bottom) / 2);
                return FromPoint(all, c);
            }
            return all.Count > 0 ? all[0] : null;
        }

        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out RECT r);
    }

    internal class ZoneSet
    {
        public string Type = "prioritygrid";
        public int N = 3;
        public int Gap = 16;
        public int Margin = 0;
        public List<Rectangle> Canvas = new List<Rectangle>();

        public List<Rectangle> Compute(Rectangle b)
        {
            return Layouts.Compute(this, b);
        }

        public ZoneSet Clone()
        {
            ZoneSet c = new ZoneSet();
            c.Type = Type; c.N = N; c.Gap = Gap; c.Margin = Margin;
            c.Canvas.AddRange(Canvas);
            return c;
        }

        public string Describe()
        {
            if (Type == "prioritygrid") return "priority grid " + N;
            if (Type == "cols") return N + " colunas";
            if (Type == "rows") return N + " linhas";
            if (Type == "grid") return "grade " + N;
            if (Type == "focus") return "foco " + N;
            if (Type == "canvas") return Canvas.Count + " zonas (canvas)";
            if (Type == "mainleft") return "principal a esquerda + " + (N - 1);
            if (Type == "mainright") return "principal a direita + " + (N - 1);
            return Type;
        }
    }

    // Layouts portados do FancyZones (PowerToys, licenca MIT).
    // Porte de FancyZonesLib/LayoutConfigurator.cpp: Focus, Rows, Columns, Grid, PriorityGrid, Custom.
    internal static class Layouts
    {
        public const int MULT = 10000;

        private class GridInfo
        {
            public int Rows;
            public int Cols;
            public int[] RowP;
            public int[] ColP;
            public int[][] Map;
        }

        private static GridInfo Pg(int rows, int cols, int[] rp, int[] cp, int[][] map)
        {
            GridInfo g = new GridInfo();
            g.Rows = rows; g.Cols = cols; g.RowP = rp; g.ColP = cp; g.Map = map;
            return g;
        }

        private static readonly GridInfo[] PriorityGrids = new GridInfo[]
        {
            Pg(1, 1, new int[] { 10000 }, new int[] { 10000 }, new int[][] { new int[] { 0 } }),
            Pg(1, 2, new int[] { 10000 }, new int[] { 6667, 3333 }, new int[][] { new int[] { 0, 1 } }),
            Pg(1, 3, new int[] { 10000 }, new int[] { 2500, 5000, 2500 }, new int[][] { new int[] { 0, 1, 2 } }),
            Pg(2, 3, new int[] { 5000, 5000 }, new int[] { 2500, 5000, 2500 }, new int[][] { new int[] { 0, 1, 2 }, new int[] { 0, 1, 3 } }),
            Pg(2, 3, new int[] { 5000, 5000 }, new int[] { 2500, 5000, 2500 }, new int[][] { new int[] { 0, 1, 2 }, new int[] { 3, 1, 4 } }),
            Pg(3, 3, new int[] { 3333, 3334, 3333 }, new int[] { 2500, 5000, 2500 }, new int[][] { new int[] { 0, 1, 2 }, new int[] { 0, 1, 3 }, new int[] { 4, 1, 5 } }),
            Pg(3, 3, new int[] { 3333, 3334, 3333 }, new int[] { 2500, 5000, 2500 }, new int[][] { new int[] { 0, 1, 2 }, new int[] { 3, 1, 4 }, new int[] { 5, 1, 6 } }),
            Pg(3, 4, new int[] { 3333, 3334, 3333 }, new int[] { 2500, 2500, 2500, 2500 }, new int[][] { new int[] { 0, 1, 2, 3 }, new int[] { 4, 1, 2, 5 }, new int[] { 6, 1, 2, 7 } }),
            Pg(3, 4, new int[] { 3333, 3334, 3333 }, new int[] { 2500, 2500, 2500, 2500 }, new int[][] { new int[] { 0, 1, 2, 3 }, new int[] { 4, 1, 2, 5 }, new int[] { 6, 1, 7, 8 } }),
            Pg(3, 4, new int[] { 3333, 3334, 3333 }, new int[] { 2500, 2500, 2500, 2500 }, new int[][] { new int[] { 0, 1, 2, 3 }, new int[] { 4, 1, 5, 6 }, new int[] { 7, 1, 8, 9 } }),
            Pg(3, 4, new int[] { 3333, 3334, 3333 }, new int[] { 2500, 2500, 2500, 2500 }, new int[][] { new int[] { 0, 1, 2, 3 }, new int[] { 4, 1, 5, 6 }, new int[] { 7, 8, 9, 10 } }),
        };

        public static List<Rectangle> Compute(ZoneSet zs, Rectangle b)
        {
            int n = zs.N < 1 ? 1 : zs.N;
            int sp = zs.Gap < 0 ? 0 : zs.Gap;
            Rectangle area = b;
            if (zs.Type != "canvas" && zs.Margin > 0)
            {
                area = Rectangle.Inflate(b, -zs.Margin, -zs.Margin);
                if (area.Width < 60) area.Width = 60;
                if (area.Height < 60) area.Height = 60;
            }
            if (zs.Type == "canvas") return zs.Canvas.Count == 0 ? PriorityGrid(b, 3, sp) : Canvas(b, zs.Canvas);
            if (zs.Type == "rows") return Rows(area, n, sp);
            if (zs.Type == "grid") return Grid(area, n, sp);
            if (zs.Type == "prioritygrid") return PriorityGrid(area, n, sp);
            if (zs.Type == "focus") return Focus(area, n);
            if (zs.Type == "mainleft" || zs.Type == "mainright") return MainSide(area, n, sp, zs.Type == "mainright");
            return Columns(area, n, sp);
        }

        private static List<Rectangle> CalculateGridZones(Rectangle area, GridInfo g, int spacing)
        {
            List<Rectangle> zones = new List<Rectangle>();
            int totalWidth = area.Width;
            int totalHeight = area.Height;
            int[] rowStart = new int[g.Rows], rowEnd = new int[g.Rows];
            int[] colStart = new int[g.Cols], colEnd = new int[g.Cols];
            int acc = 0;
            for (int r = 0; r < g.Rows; r++)
            {
                rowStart[r] = acc * totalHeight / MULT;
                acc += g.RowP[r];
                rowEnd[r] = acc * totalHeight / MULT;
            }
            acc = 0;
            for (int c = 0; c < g.Cols; c++)
            {
                colStart[c] = acc * totalWidth / MULT;
                acc += g.ColP[c];
                colEnd[c] = acc * totalWidth / MULT;
            }
            for (int r = 0; r < g.Rows; r++)
            {
                for (int c = 0; c < g.Cols; c++)
                {
                    int id = g.Map[r][c];
                    bool startsRow = (r == 0) || (g.Map[r - 1][c] != id);
                    bool startsCol = (c == 0) || (g.Map[r][c - 1] != id);
                    if (!startsRow || !startsCol) continue;
                    int left = colStart[c];
                    int top = rowStart[r];
                    int maxRow = r;
                    while (maxRow + 1 < g.Rows && g.Map[maxRow + 1][c] == id) maxRow++;
                    int maxCol = c;
                    while (maxCol + 1 < g.Cols && g.Map[r][maxCol + 1] == id) maxCol++;
                    int right = colEnd[maxCol];
                    int bottom = rowEnd[maxRow];
                    top += r == 0 ? spacing : spacing / 2;
                    bottom -= maxRow == g.Rows - 1 ? spacing : spacing / 2;
                    left += c == 0 ? spacing : spacing / 2;
                    right -= maxCol == g.Cols - 1 ? spacing : spacing / 2;
                    if (right - left > 8 && bottom - top > 8)
                        zones.Add(Rectangle.FromLTRB(area.X + left, area.Y + top, area.X + right, area.Y + bottom));
                }
            }
            return zones;
        }

        public static List<Rectangle> Focus(Rectangle area, int zoneCount)
        {
            List<Rectangle> zones = new List<Rectangle>();
            int left = 100;
            int top = 100;
            int right = left + (int)(area.Width * 0.4);
            int bottom = top + (int)(area.Height * 0.4);
            int incX = zoneCount <= 1 ? 0 : 50;
            int incY = zoneCount <= 1 ? 0 : 50;
            for (int i = 0; i < zoneCount; i++)
            {
                Rectangle r = Rectangle.FromLTRB(area.X + left, area.Y + top, area.X + right, area.Y + bottom);
                if (r.Width > 8 && r.Height > 8) zones.Add(r);
                left += incX; right += incX; bottom += incY; top += incY;
            }
            return zones;
        }

        public static List<Rectangle> Rows(Rectangle area, int zoneCount, int spacing)
        {
            List<Rectangle> zones = new List<Rectangle>();
            if (zoneCount == 0) return zones;
            int totalWidth = area.Width - (spacing * 2);
            int totalHeight = area.Height - (spacing * (zoneCount + 1));
            int top = spacing;
            int left = spacing;
            for (int i = 0; i < zoneCount; i++)
            {
                int right = totalWidth + spacing;
                int bottom = top + (i + 1) * totalHeight / zoneCount - i * totalHeight / zoneCount;
                Rectangle r = Rectangle.FromLTRB(area.X + left, area.Y + top, area.X + right, area.Y + bottom);
                if (r.Width > 8 && r.Height > 8) zones.Add(r);
                top = bottom + spacing;
            }
            return zones;
        }

        public static List<Rectangle> Columns(Rectangle area, int zoneCount, int spacing)
        {
            List<Rectangle> zones = new List<Rectangle>();
            if (zoneCount == 0) return zones;
            int totalWidth = area.Width - (spacing * (zoneCount + 1));
            int totalHeight = area.Height - (spacing * 2);
            int top = spacing;
            int left = spacing;
            for (int i = 0; i < zoneCount; i++)
            {
                int right = left + (i + 1) * totalWidth / zoneCount - i * totalWidth / zoneCount;
                int bottom = totalHeight + spacing;
                Rectangle r = Rectangle.FromLTRB(area.X + left, area.Y + top, area.X + right, area.Y + bottom);
                if (r.Width > 8 && r.Height > 8) zones.Add(r);
                left = right + spacing;
            }
            return zones;
        }

        public static List<Rectangle> Grid(Rectangle area, int zoneCount, int spacing)
        {
            if (zoneCount == 0) return new List<Rectangle>();
            int rows = 1;
            while (zoneCount / rows >= rows) rows++;
            rows--;
            int cols = zoneCount / rows;
            if (zoneCount % rows != 0) cols++;
            GridInfo g = new GridInfo();
            g.Rows = rows; g.Cols = cols;
            g.RowP = new int[rows];
            g.ColP = new int[cols];
            for (int r = 0; r < rows; r++) g.RowP[r] = MULT * (r + 1) / rows - MULT * r / rows;
            for (int c = 0; c < cols; c++) g.ColP[c] = MULT * (c + 1) / cols - MULT * c / cols;
            g.Map = new int[rows][];
            for (int r = 0; r < rows; r++) g.Map[r] = new int[cols];
            int index = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    g.Map[r][c] = index++;
                    if (index == zoneCount) index--;
                }
            }
            return CalculateGridZones(area, g, spacing);
        }

        public static List<Rectangle> PriorityGrid(Rectangle area, int zoneCount, int spacing)
        {
            if (zoneCount <= 0) return new List<Rectangle>();
            if (zoneCount <= PriorityGrids.Length) return CalculateGridZones(area, PriorityGrids[zoneCount - 1], spacing);
            return Grid(area, zoneCount, spacing);
        }

        public static List<Rectangle> Canvas(Rectangle area, List<Rectangle> normalized)
        {
            List<Rectangle> zones = new List<Rectangle>();
            foreach (Rectangle n in normalized)
            {
                int x = area.X + (int)Math.Round((double)n.X * area.Width / MULT);
                int y = area.Y + (int)Math.Round((double)n.Y * area.Height / MULT);
                int x2 = area.X + (int)Math.Round((double)(n.X + n.Width) * area.Width / MULT);
                int y2 = area.Y + (int)Math.Round((double)(n.Y + n.Height) * area.Height / MULT);
                int w = x2 - x;
                int h = y2 - y;
                if (x < area.X) { w -= area.X - x; x = area.X; }
                if (y < area.Y) { h -= area.Y - y; y = area.Y; }
                if (x + w > area.Right) w = area.Right - x;
                if (y + h > area.Bottom) h = area.Bottom - y;
                // encosta na borda do monitor quando falta 1-2 px (arredondamento
                // antigo deixava uma faixa fina de area morta na ponta)
                if (x - area.X <= 2) { w += x - area.X; x = area.X; }
                if (y - area.Y <= 2) { h += y - area.Y; y = area.Y; }
                if (area.Right - (x + w) <= 2) w = area.Right - x;
                if (area.Bottom - (y + h) <= 2) h = area.Bottom - y;
                if (w > 8 && h > 8) zones.Add(new Rectangle(x, y, w, h));
            }
            return zones;
        }

        // encosta a zona na borda do monitor quando ela parou a poucos pixels dela
        public static Rectangle FlushToArea(Rectangle area, Rectangle r)
        {
            if (area.IsEmpty || r.IsEmpty) return r;
            const int tol = 4;
            int l = r.Left, t = r.Top, rr = r.Right, b = r.Bottom;
            if (Math.Abs(l - area.Left) <= tol) l = area.Left;
            if (Math.Abs(t - area.Top) <= tol) t = area.Top;
            if (Math.Abs(rr - area.Right) <= tol) rr = area.Right;
            if (Math.Abs(b - area.Bottom) <= tol) b = area.Bottom;
            if (rr - l < 8 || b - t < 8) return r;
            return new Rectangle(l, t, rr - l, b - t);
        }

        public static Rectangle Normalize(Rectangle area, Rectangle r)
        {
            int x = (int)Math.Round((double)(r.X - area.X) * MULT / area.Width);
            int y = (int)Math.Round((double)(r.Y - area.Y) * MULT / area.Height);
            int w = (int)Math.Round((double)r.Width * MULT / area.Width);
            int h = (int)Math.Round((double)r.Height * MULT / area.Height);
            if (x < 0) { w += x; x = 0; }
            if (y < 0) { h += y; y = 0; }
            if (x + w > MULT) w = MULT - x;
            if (y + h > MULT) h = MULT - y;
            return new Rectangle(x, y, w, h);
        }

        private static List<Rectangle> MainSide(Rectangle area, int n, int spacing, bool rightSide)
        {
            List<Rectangle> zones = new List<Rectangle>();
            int mainW = (int)(area.Width * 0.6) - spacing / 2;
            int sideW = area.Width - mainW - spacing;
            int sideN = n - 1 < 1 ? 1 : n - 1;
            Rectangle main = new Rectangle(area.X, area.Y, mainW, area.Height);
            Rectangle side = new Rectangle(area.X + mainW + spacing, area.Y, sideW, area.Height);
            if (rightSide)
            {
                main = new Rectangle(area.X + sideW + spacing, area.Y, mainW, area.Height);
                side = new Rectangle(area.X, area.Y, sideW, area.Height);
            }
            zones.Add(main);
            int h = (area.Height - spacing * (sideN - 1)) / sideN;
            for (int i = 0; i < sideN; i++)
                zones.Add(new Rectangle(side.X, side.Y + i * (h + spacing), side.Width, h));
            return zones;
        }
    }
    internal class Pin
    {
        public string Exe;
        public string Device;
        public int Zone;
    }

    // idiomas da interface (colunas: pt-BR, en, es, fr, de, it, ru, ja, zh, tr)
    internal static class Lang
    {
        public static readonly string[] Codes = { "pt-BR", "en", "es", "fr", "de", "it", "ru", "ja", "zh", "tr" };
        public static readonly string[] Names = { "Português (Brasil)", "English", "Español", "Français", "Deutsch", "Italiano", "Русский", "日本語", "简体中文", "Türkçe" };
        public static string Current = "pt-BR";
        private static Dictionary<string, string[]> _table;

        public static void Set(string code) { Current = Normalize(code); }

        public static string Normalize(string code)
        {
            if (code == null) return "pt-BR";
            code = code.Trim();
            foreach (string c in Codes) if (string.Equals(c, code, StringComparison.OrdinalIgnoreCase)) return c;
            string low = code.ToLowerInvariant();
            if (low.StartsWith("pt")) return "pt-BR";
            if (low.StartsWith("zh")) return "zh";
            foreach (string c in Codes)
            {
                if (c == "pt-BR") continue;
                if (low.StartsWith(c)) return c;
            }
            return "en";
        }

        public static string SystemDefault()
        {
            try { return Normalize(System.Globalization.CultureInfo.CurrentUICulture.Name); }
            catch { return "pt-BR"; }
        }

        public static string T(string key)
        {
            if (_table == null) _table = Build();
            string[] tbl;
            if (!_table.TryGetValue(key, out tbl)) return key;
            int idx = 0;
            for (int i = 0; i < Codes.Length; i++) if (Codes[i] == Current) { idx = i; break; }
            if (idx < tbl.Length && tbl[idx] != null && tbl[idx].Length > 0) return tbl[idx];
            return tbl[0];
        }

        public static string F(string key, params object[] args)
        {
            string s = T(key);
            try { return string.Format(s, args); }
            catch { return s; }
        }

        public static string[] TypeNames()
        {
            return new string[] { T("t.pg"), T("t.grid"), T("t.cols"), T("t.rows"), T("t.focus"), T("t.left"), T("t.right"), T("t.canvas") };
        }

        private static Dictionary<string, string[]> Build()
        {
            string[][] rows = new string[][]
            {
                new string[] { "title", "Zonas de encaixe", "Window snapping zones", "Zonas de acople", "Zones de fenêtre", "Fensterzonen", "Zone di aggancio", "Зоны окон", "ウィンドウゾーン", "窗口区域", "Pencere bölgeleri" },
                new string[] { "c.layout", "MONITOR E LAYOUT", "MONITOR AND LAYOUT", "MONITOR Y DISEÑO", "ÉCRAN ET DISPOSITION", "MONITOR UND LAYOUT", "MONITOR E LAYOUT", "МОНИТОР И СХЕМА", "モニターとレイアウト", "显示器和布局", "MONİTÖR VE DÜZEN" },
                new string[] { "c.preview", "PRÉVIA", "PREVIEW", "VISTA PREVIA", "APERÇU", "VORSCHAU", "ANTEPRIMA", "ПРЕДПРОСМОТР", "プレビュー", "预览", "ÖNİZLEME" },
                new string[] { "c.options", "OPÇÕES", "OPTIONS", "OPCIONES", "OPTIONS", "OPTIONEN", "OPZIONI", "НАСТРОЙКИ", "オプション", "选项", "SEÇENEKLER" },
                new string[] { "monitor", "Monitor", "Monitor", "Monitor", "Écran", "Monitor", "Monitor", "Монитор", "モニター", "显示器", "Monitör" },
                new string[] { "layout", "Layout", "Layout", "Diseño", "Disposition", "Layout", "Layout", "Схема", "レイアウト", "布局", "Düzen" },
                new string[] { "zones", "Zonas", "Zones", "Zonas", "Zones", "Zonen", "Zone", "Зоны", "ゾーン", "区域", "Bölge" },
                new string[] { "gap", "Espaço", "Gap", "Espacio", "Espace", "Abstand", "Spazio", "Отступ", "間隔", "间距", "Boşluk" },
                new string[] { "border", "Borda", "Border", "Borde", "Bord", "Rand", "Bordo", "Край", "境界幅", "边距", "Kenar" },
                new string[] { "language", "Idioma", "Language", "Idioma", "Langue", "Sprache", "Lingua", "Язык", "言語", "语言", "Dil" },
                new string[] { "principal", "principal", "primary", "principal", "principal", "Haupt", "principale", "основной", "メイン", "主", "ana" },
                new string[] { "remember", "Lembrar onde a janela foi arrastada", "Remember where windows were dragged", "Recordar dónde se arrastró la ventana", "Mémoriser la position des fenêtres", "Fensterposition merken", "Ricorda dove sono state trascinate le finestre", "Запоминать позицию окон", "ウィンドウの位置を記憶", "记住窗口拖动的位a置", "Pencerenin bırakıldığı yeri hatırla" },
                new string[] { "checkupd", "Verificar atualizações", "Check for updates", "Buscar actualizaciones", "Vérifier les mises à jour", "Nach Updates suchen", "Controlla aggiornamenti", "Проверить обновления", "アップデートを確認", "检查更新", "Güncellemeleri denetle" },
                new string[] { "forget", "Esquecer posições", "Forget positions", "Olvidar posiciones", "Oublier les positions", "Positionen vergessen", "Dimentica posizioni", "Забыть позиции", "位置を忘れる", "忘记位置", "Konumları unut" },
                new string[] { "editzones", "Editar zonas", "Edit zones", "Editar zonas", "Modifier les zones", "Zonen bearbeiten", "Modifica zone", "Изменить зоны", "ゾーンを編集", "编辑区域", "Bölgeleri düzenle" },
                new string[] { "save", "Salvar", "Save", "Guardar", "Enregistrer", "Speichern", "Salva", "Сохранить", "保存", "保存", "Kaydet" },
                new string[] { "close", "Fechar", "Close", "Cerrar", "Fermer", "Schließen", "Chiudi", "Закрыть", "閉じる", "关闭", "Kapat" },
                new string[] { "s.rememberon", "As janelas vão reabrir onde você deixou.", "Windows will reopen where you left them.", "Las ventanas se abrirán donde las dejó.", "Les fenêtres rouvriront où vous les avez laissées.", "Fenster öffnen wieder an der letzten Position.", "Le finestre si riapriranno dove le hai lasciate.", "Окна откроются там, где вы их оставили.", "ウィンドウは前回の位置で開きます。", "窗口将在您放置的位置打开。", "Pencereler bıraktığınız yerde açılacak." },
                new string[] { "s.rememberoff", "As janelas abrem no lugar padrão do programa.", "Windows open at the app's default position.", "Las ventanas se abren en el lugar predeterminado.", "Les fenêtres s'ouvrent à leur position par défaut.", "Fenster öffnen an der Standardposition.", "Le finestre si aprono nella posizione predefinita.", "Окна открываются по умолчанию.", "ウィンドウは既定の位置で開きます。", "窗口将在默认位置打开。", "Pencereler varsayılan konumda açılır." },
                new string[] { "s.checking", "Procurando versão nova...", "Looking for a new version...", "Buscando una versión nueva...", "Recherche d'une nouvelle version...", "Suche nach neuer Version...", "Cerco una nuova versione...", "Поиск новой версии...", "新しいバージョンを探しています...", "正在查找新版本...", "Yeni sürüm aranıyor..." },
                new string[] { "s.forgot", "Posições esquecidas: as janelas voltam a abrir no lugar padrão.", "Positions forgotten: windows open at their default position again.", "Posiciones olvidadas: las ventanas vuelven a abrirse por defecto.", "Positions oubliées : les fenêtres rouvrent par défaut.", "Positionen vergessen: Fenster öffnen wieder standardmäßig.", "Posizioni dimenticate: le finestre tornano alla posizione predefinita.", "Позиции забыты: окна снова открываются по умолчанию.", "位置を忘れました：ウィンドウは既定の位置で開きます。", "已忘记位置：窗口将恢复默认位置。", "Konumlar unutuldu: pencereler varsayılan konumda açılır." },
                new string[] { "s.saved", "Layout salvo para {0}.", "Layout saved for {0}.", "Diseño guardado para {0}.", "Disposition enregistrée pour {0}.", "Layout für {0} gespeichert.", "Layout salvato per {0}.", "Схема сохранена: {0}.", "{0} のレイアウトを保存しました。", "已为 {0} 保存布局。", "{0} için düzen kaydedildi." },
                new string[] { "m.remembered", "{0} posição(ões) lembrada(s)", "{0} remembered position(s)", "{0} posición(es) recordada(s)", "{0} position(s) mémorisée(s)", "{0} gemerkte Position(en)", "{0} posizione(i) memorizzata(e)", "Запомнено позиций: {0}", "記憶した位置: {0}", "已记住 {0} 个位置", "İstenen konum: {0}" },
                new string[] { "m.monitor", "Monitor {0}", "Monitor {0}", "Monitor {0}", "Écran {0}", "Monitor {0}", "Monitor {0}", "Монитор {0}", "モニター {0}", "显示器 {0}", "Monitör {0}" },
                new string[] { "menu.show", "Mostrar zonas (Ctrl+Alt+Z)", "Show zones (Ctrl+Alt+Z)", "Mostrar zonas (Ctrl+Alt+Z)", "Afficher les zones (Ctrl+Alt+Z)", "Zonen anzeigen (Ctrl+Alt+Z)", "Mostra zone (Ctrl+Alt+Z)", "Показать зоны (Ctrl+Alt+Z)", "ゾーンを表示 (Ctrl+Alt+Z)", "显示区域 (Ctrl+Alt+Z)", "Bölgeleri göster (Ctrl+Alt+Z)" },
                new string[] { "menu.config", "Configurar layout (Ctrl+Alt+C)", "Configure layout (Ctrl+Alt+C)", "Configurar diseño (Ctrl+Alt+C)", "Configurer la disposition (Ctrl+Alt+C)", "Layout einrichten (Ctrl+Alt+C)", "Configura layout (Ctrl+Alt+C)", "Настроить схему (Ctrl+Alt+C)", "レイアウト設定 (Ctrl+Alt+C)", "设置布局 (Ctrl+Alt+C)", "Düzeni ayarla (Ctrl+Alt+C)" },
                new string[] { "menu.reapply", "Reaplicar janelas fixadas (Ctrl+Alt+R)", "Re-apply pinned windows (Ctrl+Alt+R)", "Reaplicar ventanas fijadas (Ctrl+Alt+R)", "Réappliquer les fenêtres épinglées (Ctrl+Alt+R)", "Angeheftete Fenster neu anordnen (Ctrl+Alt+R)", "Riapplica finestre fissate (Ctrl+Alt+R)", "Применить закреплённые (Ctrl+Alt+R)", "固定ウィンドウを再適用 (Ctrl+Alt+R)", "重新应用固定窗口 (Ctrl+Alt+R)", "Sabit pencereleri uygula (Ctrl+Alt+R)" },
                new string[] { "menu.updates", "Verificar atualizações", "Check for updates", "Buscar actualizaciones", "Vérifier les mises à jour", "Nach Updates suchen", "Controlla aggiornamenti", "Проверить обновления", "アップデートを確認", "检查更新", "Güncellemeleri denetle" },
                new string[] { "menu.about", "Sobre o {0}", "About {0}", "Acerca de {0}", "À propos de {0}", "Über {0}", "Informazioni su {0}", "О программе {0}", "{0} について", "关于 {0}", "{0} hakkında" },
                new string[] { "menu.exit", "Sair", "Exit", "Salir", "Quitter", "Beenden", "Esci", "Выход", "終了", "退出", "Çıkış" },
                new string[] { "menu.apoie", "Apoie o projeto", "Support the project", "Apoya el proyecto", "Soutenir le projet", "Projekt unterstützen", "Sostieni il progetto", "Поддержать проект", "プロジェクトを支援", "支持这个项目", "Projeyi destekle" },
                new string[] { "donate.sub", "Os apps são gratuitos. Se quiser ajudar a manter o servidor no ar, qualquer valor faz diferença.", "The apps are free. If you want to help keep the server running, any amount makes a difference.", "Las apps son gratuitas. Si quieres ayudar a mantener el servidor en línea, cualquier cantidad hace la diferencia.", "Les applis sont gratuites. Si vous voulez aider à garder le serveur en ligne, tout montant compte.", "Die Apps sind kostenlos. Wenn Sie helfen möchten, den Server online zu halten, zählt jeder Betrag.", "Le app sono gratuite. Se vuoi aiutare a mantenere il server online, qualsiasi importo fa la differenza.", "Приложения бесплатны. Если хотите помочь держать сервер в сети, любая сумма важна.", "アプリは無料です。サーバーを維持するために、どんな金額でも助かります。", "应用是免费的。如果你想帮助服务器继续运行，任何金额都有意义。", "Uygulamalar ücretsiz. Sunucuyu ayakta tutmaya yardımcı olmak isterseniz her tutar önemlidir." },
                new string[] { "donate.now", "Doar agora", "Donate now", "Donar ahora", "Donner maintenant", "Jetzt spenden", "Dona ora", "Поддержать сейчас", "今すぐ支援", "现在捐赠", "Şimdi bağış yap" },
                new string[] { "donate.copy", "Copiar código Pix", "Copy Pix code", "Copiar código Pix", "Copier le code Pix", "Pix-Code kopieren", "Copia codice Pix", "Копировать код Pix", "Pixコードをコピー", "复制 Pix 代码", "Pix kodunu kopyala" },
                new string[] { "donate.copied", "Código Pix copiado! Abra o app do banco e use Pix › Copiar e colar.", "Pix code copied! Open your bank app and use Pix › Copy and paste.", "¡Código Pix copiado! Abre la app del banco y usa Pix › Copiar y pegar.", "Code Pix copié ! Ouvrez l'appli de votre banque et utilisez Pix › Copier-coller.", "Pix-Code kopiert! Öffnen Sie Ihre Bank-App und nutzen Sie Pix › Einfügen.", "Codice Pix copiato! Apri l'app della banca e usa Pix › Copia e incolla.", "Код Pix скопирован! Откройте приложение банка и выберите Pix › Вставить.", "Pixコードをコピーしました。銀行アプリでPix › コピーして貼り付けを使ってください。", "Pix 代码已复制！打开银行应用，选择 Pix › 复制粘贴。", "Pix kodu kopyalandı! Banka uygulamanızı açıp Pix › Kopyala ve yapıştır kullanın." },
                new string[] { "donate.failed", "Não foi possível copiar. Selecione o texto manualmente.", "Could not copy. Select the text manually.", "No se pudo copiar. Selecciona el texto manualmente.", "Impossible de copier. Sélectionnez le texte manuellement.", "Kopieren nicht möglich. Wählen Sie den Text manuell aus.", "Impossibile copiare. Seleziona il testo manualmente.", "Не удалось скопировать. Выделите текст вручную.", "コピーできませんでした。手動でテキストを選択してください。", "无法复制，请手动选择文本。", "Kopyalanamadı. Metni elle seçin." },
                new string[] { "donate.key", "Chave: {0}  ·  qualquer valor  ·  obrigado!", "Key: {0}  ·  any amount  ·  thank you!", "Clave: {0}  ·  cualquier cantidad  ·  ¡gracias!", "Clé : {0}  ·  tout montant  ·  merci !", "Schlüssel: {0}  ·  jeder Betrag  ·  danke!", "Chiave: {0}  ·  qualsiasi importo  ·  grazie!", "Ключ: {0}  ·  любая сумма  ·  спасибо!", "キー: {0}  ·  金額自由  ·  ありがとう！", "密钥：{0}  ·  任意金额  ·  谢谢！", "Anahtar: {0}  ·  her tutar  ·  teşekkürler!" },
                new string[] { "donate.scan", "Aponte a câmera do seu banco para o QR Code ou copie o código e cole no app.", "Point your bank app at the QR code, or copy the code and paste it in the app.", "Apunta la cámara de tu banco al QR o copia el código y pégalo en la app.", "Scannez le QR avec votre banque, ou copiez le code et collez-le dans l'appli.", "Scannen Sie den QR-Code mit Ihrer Bank-App oder kopieren Sie den Code.", "Inquadra il QR con l'app della banca oppure copia il codice e incollalo.", "Наведите камеру банка на QR-код или скопируйте код и вставьте в приложении.", "銀行アプリでQRを読み取るか、コードをコピーして貼り付けてください。", "用银行应用扫描二维码，或复制代码粘贴到应用中。", "Banka uygulamanızla QR'ı okutun ya da kodu kopyalayıp uygulamaya yapıştırın." },
                new string[] { "donate.discord", "Falar no Discord", "Chat on Discord", "Hablar en Discord", "Discuter sur Discord", "Auf Discord schreiben", "Parla su Discord", "Написать в Discord", "Discordで話す", "在 Discord 联系", "Discord'da konuş" },
                new string[] { "tip.uptodate", "Você já está na versão mais recente (v{0}).", "You are on the latest version (v{0}).", "Ya tienes la última versión (v{0}).", "Vous êtes à jour (v{0}).", "Sie sind aktuell (v{0}).", "Hai già l'ultima versione (v{0}).", "У вас последняя версия (v{0}).", "最新バージョンです (v{0})。", "已是最新版本 (v{0})。", "En son sürümdesiniz (v{0})." },
                new string[] { "upd.title", "Atualização disponível", "Update available", "Actualización disponible", "Mise à jour disponible", "Update verfügbar", "Aggiornamento disponibile", "Доступно обновление", "アップデートがあります", "有可用更新", "Güncelleme var" },
                new string[] { "upd.version", "versão {0}  →  {1}", "version {0}  →  {1}", "versión {0}  →  {1}", "version {0}  →  {1}", "Version {0}  →  {1}", "versione {0}  →  {1}", "версия {0}  →  {1}", "バージョン {0}  →  {1}", "版本 {0}  →  {1}", "sürüm {0}  →  {1}" },
                new string[] { "upd.later", "Depois", "Later", "Después", "Plus tard", "Später", "Dopo", "Позже", "後で", "以后", "Sonra" },
                new string[] { "upd.now", "Atualizar agora", "Update now", "Actualizar ahora", "Mettre à jour", "Jetzt aktualisieren", "Aggiorna ora", "Обновить", "今すぐ更新", "立即更新", "Şimdi güncelle" },
                new string[] { "upd.again", "Tentar de novo", "Try again", "Reintentar", "Réessayer", "Erneut versuchen", "Riprova", "Повторить", "再試行", "重试", "Tekrar dene" },
                new string[] { "upd.downloading", "Baixando a versão {0}...", "Downloading version {0}...", "Descargando la versión {0}...", "Téléchargement de la version {0}...", "Version {0} wird geladen...", "Scaricando la versione {0}...", "Загрузка версии {0}...", "バージョン {0} をダウンロード中...", "正在下载版本 {0}...", "Sürüm {0} indiriliyor..." },
                new string[] { "upd.failed", "Não foi possível baixar agora. Tente mais tarde.", "Could not download now. Try again later.", "No se pudo descargar ahora. Inténtelo más tarde.", "Téléchargement impossible. Réessayez plus tard.", "Download fehlgeschlagen. Später erneut versuchen.", "Download non riuscito. Riprova più tardi.", "Не удалось скачать. Попробуйте позже.", "今はダウンロードできません。後でもう一度。", "暂时无法下载，请稍后重试。", "Şimdi indirilemedi. Sonra deneyin." },
                new string[] { "upd.notes", "Melhorias e correções do Snoop WinZones.", "Improvements and fixes for Snoop WinZones.", "Mejoras y correcciones de Snoop WinZones.", "Améliorations de Snoop WinZones.", "Verbesserungen für Snoop WinZones.", "Miglioramenti di Snoop WinZones.", "Улучшения Snoop WinZones.", "Snoop WinZones の改善。", "Snoop WinZones 的改进。", "Snoop WinZones geliştirmeleri." },
                new string[] { "t.pg", "Priority Grid", "Priority Grid", "Cuadrícula prioritaria", "Grille prioritaire", "Priority Grid", "Griglia prioritaria", "Priority Grid", "プライオリティ", "优先网格", "Öncelikli ızgara" },
                new string[] { "t.grid", "Grade", "Grid", "Cuadrícula", "Grille", "Raster", "Griglia", "Сетка", "グリッド", "网格", "Izgara" },
                new string[] { "t.cols", "Colunas", "Columns", "Columnas", "Colonnes", "Spalten", "Colonne", "Столбцы", "列", "列", "Sütunlar" },
                new string[] { "t.rows", "Linhas", "Rows", "Filas", "Lignes", "Zeilen", "Righe", "Строки", "行", "行", "Satırlar" },
                new string[] { "t.focus", "Foco", "Focus", "Enfoque", "Focus", "Fokus", "Focus", "Фокус", "フォーカス", "聚焦", "Odak" },
                new string[] { "t.left", "Principal esquerda", "Main left", "Principal izquierda", "Principale à gauche", "Haupt links", "Principale a sinistra", "Главное слева", "メイン左", "主区在左", "Ana sol" },
                new string[] { "t.right", "Principal direita", "Main right", "Principal derecha", "Principale à droite", "Haupt rechts", "Principale a destra", "Главное справа", "メイン右", "主区在右", "Ana sağ" },
                new string[] { "t.canvas", "Custom (editável)", "Custom (editable)", "Personalizado (editable)", "Personnalisé (modifiable)", "Eigene (bearbeitbar)", "Personalizzato (modificabile)", "Своя схема (правка)", "カスタム (編集可)", "自定义（可编辑）", "Özel (düzenlenebilir)" },
                new string[] { "cv.help", "Arraste para criar   ·   arraste uma zona para mover   ·   alças redimensionam   ·   setas: 10 px (Shift: 1 px)   ·   Delete apaga   ·   Ctrl+Z desfaz   ·   Alt solta o ímã   ·   ENTER salva   ·   ESC sai", "Drag to create   ·   drag a zone to move   ·   handles resize   ·   arrows: 10 px (Shift: 1 px)   ·   Delete removes   ·   Ctrl+Z undoes   ·   Alt frees the magnet   ·   ENTER saves   ·   ESC exits", "Arrastre para crear   ·   arrastre una zona para mover   ·   las asas redimensionan   ·   flechas: 10 px (Shift: 1 px)   ·   Supr borra   ·   Ctrl+Z deshace   ·   Alt libera el imán   ·   ENTER guarda   ·   ESC sale", "Glissez pour créer   ·   glissez une zone pour la déplacer   ·   les poignées redimensionnent   ·   flèches : 10 px (Maj : 1 px)   ·   Suppr efface   ·   Ctrl+Z annule   ·   Alt libère l'aimant   ·   ENTRÉE valide   ·   ÉCHAP quitte", "Ziehen erstellt   ·   Zone ziehen zum Verschieben   ·   Griffe skalieren   ·   Pfeile: 10 px (Umschalt: 1 px)   ·   Entf löscht   ·   Ctrl+Z rückgängig   ·   Alt löst den Magneten   ·   ENTER speichert   ·   ESC beendet", "Trascina per creare   ·   trascina una zona per spostarla   ·   le maniglie ridimensionano   ·   frecce: 10 px (Shift: 1 px)   ·   Canc elimina   ·   Ctrl+Z annulla   ·   Alt libera il magnete   ·   INVIO salva   ·   ESC esce", "Тяните, чтобы создать   ·   тяните зону, чтобы переместить   ·   маркеры меняют размер   ·   стрелки: 10 px (Shift: 1 px)   ·   Del удаляет   ·   Ctrl+Z отменяет   ·   Alt отключает магнит   ·   ENTER сохраняет   ·   ESC выход", "ドラッグで作成   ·   ゾーンをドラッグで移動   ·   ハンドルでサイズ変更   ·   矢印: 10 px (Shift: 1 px)   ·   Delete 削除   ·   Ctrl+Z 元に戻す   ·   Alt で吸着解除   ·   ENTER 保存   ·   ESC 終了", "拖拽创建   ·   拖动区域移动   ·   拖动手柄缩放   ·   方向键：10 px（Shift：1 px）   ·   Delete 删除   ·   Ctrl+Z 撤销   ·   Alt 取消吸附   ·   ENTER 保存   ·   ESC 退出", "Sürükle oluştur   ·   bölgeyi sürükle taşı   ·   tutamaçlar boyutlandırır   ·   oklar: 10 px (Shift: 1 px)   ·   Delete siler   ·   Ctrl+Z geri alır   ·   Alt mıknatısı bırakır   ·   ENTER kaydeder   ·   ESC çıkar" },
                new string[] { "cv.count", "zonas: {0}", "zones: {0}", "zonas: {0}", "zones : {0}", "Zonen: {0}", "zone: {0}", "зон: {0}", "ゾーン: {0}", "区域：{0}", "bölge: {0}" },
                new string[] { "cv.hud", "EDITAR ZONAS PERSONALIZADAS", "EDIT CUSTOM ZONES", "EDITAR ZONAS PERSONALIZADAS", "MODIFIER LES ZONES PERSONNALISÉES", "EIGENE ZONEN BEARBEITEN", "MODIFICA LE ZONE PERSONALIZZATE", "ПРАВКА СВОЕЙ СХЕМЫ", "カスタムゾーンを編集", "编辑自定义区域", "ÖZEL BÖLGELERİ DÜZENLE" },
                new string[] { "cv.undo", "Desfazer", "Undo", "Deshacer", "Annuler", "Rückgängig", "Annulla", "Отменить", "元に戻す", "撤销", "Geri al" },
                new string[] { "cv.clear", "Limpar", "Clear", "Limpiar", "Effacer", "Leeren", "Svuota", "Очистить", "クリア", "清空", "Temizle" },
                new string[] { "cv.new", "Nova zona", "New zone", "Nueva zona", "Nouvelle zone", "Neue Zone", "Nuova zona", "Новая зона", "ゾーンを追加", "新建区域", "Yeni bölge" },
                new string[] { "c.dragsnap", "Encaixar só arrastando (sem Shift)", "Snap by just dragging (no Shift)", "Acoplar solo arrastrando (sin Shift)", "Aligner en glissant (sans Maj)", "Nur beim Ziehen einrasten (ohne Umschalt)", "Aggancia solo trascinando (senza Shift)", "Прилипание перетаскиванием (без Shift)", "ドラッグだけでスナップ（Shift 不要）", "仅拖动即可吸附（无需 Shift）", "Sürükleyerek yapıştır (Shift'siz)" },
                new string[] { "s.dragsnapon", "Encaixe automático ligado: arraste a janela e solte sobre a zona.", "Auto snap on: drag a window and drop it on a zone.", "Acople automático activado: arrastra y suelta sobre la zona.", "Alignement auto activé : glissez et déposez sur la zone.", "Auto-Einrasten an: Fenster ziehen und auf der Zone loslassen.", "Aggancio automatico attivo: trascina e rilascia sulla zona.", "Автоприлипание включено: перетащите окно на зону.", "自動スナップ ON：ウィンドウをドラッグしてゾーンで離す", "自动吸附已开启：拖动窗口并放到区域上", "Otomatik yerleştirme açık: pencereyi sürükleyip bölgeye bırakın." },
                new string[] { "s.dragsnapoff", "Encaixe automático desligado: use Shift + arrastar.", "Auto snap off: use Shift + drag.", "Acople automático desactivado: usa Shift + arrastrar.", "Alignement auto désactivé : utilisez Maj + glisser.", "Auto-Einrasten aus: Shift + Ziehen verwenden.", "Aggancio automatico disattivo: usa Shift + trascina.", "Автоприлипание выкл.: Shift + перетаскивание.", "自動スナップ OFF：Shift + ドラッグを使用", "自动吸附已关闭：使用 Shift + 拖动", "Otomatik yerleştirme kapalı: Shift + sürükle." },
                new string[] { "toast.canvas", "{0} zonas salvas", "{0} zones saved", "{0} zonas guardadas", "{0} zones enregistrées", "{0} Zonen gespeichert", "{0} zone salvate", "Сохранено зон: {0}", "ゾーン {0} 個を保存しました", "已保存 {0} 个区域", "{0} bölge kaydedildi" },
                new string[] { "toast.pinned", "{0} fixado na zona {1}", "{0} pinned to zone {1}", "{0} fijado en la zona {1}", "{0} épinglé dans la zone {1}", "{0} an Zone {1} geheftet", "{0} fissato nella zona {1}", "{0} закреплён в зоне {1}", "{0} をゾーン {1} に固定しました", "{0} 已固定到区域 {1}", "{0}, {1}. bölgeye sabitlendi" },
                new string[] { "about.body", "Zonas de encaixe para Windows, no estilo do Snoop App's.\nCtrl+Alt+Z mostra as zonas - Ctrl+Alt+1-9 encaixa - Shift+arrastar encaixa com o mouse.\n\n\nAlgoritmos de layout portados do FancyZones (PowerToys, Microsoft - MIT).\n\n\n", "Window snapping zones for Windows, in the Snoop App's style.\nCtrl+Alt+Z shows zones - Ctrl+Alt+1-9 snaps - Shift+drag snaps with the mouse.\n\n\nLayout algorithms ported from FancyZones (PowerToys, Microsoft - MIT).\n\n\n", "Zonas de acople para Windows, al estilo Snoop App's.\nCtrl+Alt+Z muestra las zonas - Ctrl+Alt+1-9 acopla - Shift+arrastrar acopla.\n\n\nAlgoritmos de FancyZones (PowerToys, Microsoft - MIT).\n\n\n", "Zones d'accroche pour Windows, style Snoop App's.\nCtrl+Alt+Z affiche les zones - Ctrl+Alt+1-9 accroche - Maj+glisser accroche.\n\n\nAlgorithmes de FancyZones (PowerToys, Microsoft - MIT).\n\n\n", "Fensterzonen für Windows im Snoop App's-Stil.\nCtrl+Alt+Z zeigt Zonen - Ctrl+Alt+1-9 ordnet an - Umschalt+Ziehen ordnet an.\n\n\nLayouts von FancyZones (PowerToys, Microsoft - MIT).\n\n\n", "Zone di aggancio per Windows, stile Snoop App's.\nCtrl+Alt+Z mostra le zone - Ctrl+Alt+1-9 aggancia - Shift+trascina aggancia.\n\n\nAlgoritmi di FancyZones (PowerToys, Microsoft - MIT).\n\n\n", "Зоны окон для Windows в стиле Snoop App's.\nCtrl+Alt+Z показывает зоны - Ctrl+Alt+1-9 устанавливает - Shift+перетаскивание.\n\n\nАлгоритмы из FancyZones (PowerToys, Microsoft - MIT).\n\n\n", "Windows 用のウィンドウゾーン（Snoop App's スタイル）。\nCtrl+Alt+Z でゾーン表示 - Ctrl+Alt+1-9 で配置 - Shift+ドラッグで配置。\n\n\nレイアウトは FancyZones (PowerToys, Microsoft - MIT) より。\n\n\n", "Windows 窗口区域（Snoop App's 风格）。\nCtrl+Alt+Z 显示区域 - Ctrl+Alt+1-9 对齐 - Shift+拖拽对齐。\n\n\n布局算法来自 FancyZones (PowerToys, Microsoft - MIT)。\n\n\n", "Windows için pencere bölgeleri (Snoop App's tarzı).\nCtrl+Alt+Z bölgeleri gösterir - Ctrl+Alt+1-9 yerleştirir - Shift+sürükle yerleştirir.\n\n\nDüzenler FancyZones (PowerToys, Microsoft - MIT) temellidir.\n\n\n" },
                new string[] { "toast.unpinned", "{0} desafixado", "{0} unpinned", "{0} ya no está fijado", "{0} déépinglé", "{0} gelöst", "{0} rimosso", "{0} откреплён", "{0} の固定を解除しました", "{0} 已取消固定", "{0} sabitlemesi kaldırıldı" },
            };
            Dictionary<string, string[]> d = new Dictionary<string, string[]>(rows.Length);
            foreach (string[] r in rows) d[r[0]] = new string[] { r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8], r[9], r[10] };
            return d;
        }
    }
    // ultima posicao conhecida de uma janela (retangulo normalizado 0..10000 no monitor)
    internal class Placement
    {
        public string Exe;
        public string Device;
        public Rectangle R;
        // titulo da janela no momento em que a posicao foi guardada. O mesmo programa pode ter
        // varias janelas (duas do Chrome, uma no YouTube e outra no Musescore): sem isso a
        // ultima gravada sobrescrevia a outra e a posicao ficava oscilando entre elas
        public string Title = "";
    }

    internal class Config
    {
        public Dictionary<string, ZoneSet> Layouts = new Dictionary<string, ZoneSet>();
        public List<Pin> Pins = new List<Pin>();
        public List<Placement> Positions = new List<Placement>();
        public bool RememberPositions = true;
        // encaixa a janela so arrastando, sem precisar segurar Shift
        public bool SnapOnDrag = false;
        public string Language = "";
        private string _path;

        public Placement FindPlacement(string exe)
        {
            if (exe == null) return null;
            for (int i = 0; i < Positions.Count; i++)
                if (string.Equals(Positions[i].Exe, exe, StringComparison.OrdinalIgnoreCase)
                        && Positions[i].Title.Length == 0) return Positions[i];
            return null;
        }

        /// <summary>Procurar a posicao de uma janela. O programa sozinho (exe) e' chave de
        /// compatibilidade com as versoes anteriores; quando o titulo e' conhecido ele vale
        /// mais, porque duas janelas do mesmo programa guardam posicoes diferentes. So acha
        /// a mesma janela (titulo igual ou o mesmo prefixo) — nunca a de outra janela.</summary>
        public Placement FindPlacement(string exe, string title)
        {
            if (exe == null) return null;
            if (title == null || title.Length == 0) return FindPlacement(exe);
            Placement pai = null;
            for (int i = 0; i < Positions.Count; i++)
            {
                Placement c = Positions[i];
                if (!string.Equals(c.Exe, exe, StringComparison.OrdinalIgnoreCase) || c.Title == null || c.Title.Length == 0) continue;
                if (string.Equals(c.Title, title, StringComparison.OrdinalIgnoreCase)) return c;
                if (pai == null && TitleKey(c.Title) == TitleKey(title)) pai = c;
            }
            return pai;
        }

        private Placement Untitled(string exe)
        {
            for (int i = 0; i < Positions.Count; i++)
                if (string.Equals(Positions[i].Exe, exe, StringComparison.OrdinalIgnoreCase)
                        && (Positions[i].Title == null || Positions[i].Title.Length == 0)) return Positions[i];
            return null;
        }

        /// <summary>Pedaco do titulo que identifica a janela mesmo com outro conteudo: o
        /// YouTube muda o video, o editor muda o arquivo, e ainda assim e' a mesma janela.</summary>
        public static string TitleKey(string title)
        {
            if (title == null) return "";
            string t = title.Trim();
            int corte = t.IndexOf(" - G", StringComparison.OrdinalIgnoreCase);
            if (corte > 2) t = t.Substring(0, corte);
            if (t.Length > 48) t = t.Substring(0, 48);
            return t.Trim().ToLowerInvariant();
        }

        /// <summary>Devolve a posicao guardada para essa janela (pelo titulo) ou cria uma nova.</summary>
        public Placement Slot(string exe, string title)
        {
            if (exe == null) return null;
            string t = title == null ? "" : title.Trim();
            Placement p = t.Length == 0 ? null : FindPlacement(exe, t);
            if (p == null)
            {
                // a posicao antiga, gravada sem titulo, e' adotada pela primeira janela que
                // fechar: assim ninguem perde o que estava guardado antes da atualizacao
                p = Untitled(exe);
                if (p != null && t.Length > 0) p.Title = t;
            }
            if (p == null)
            {
                p = new Placement();
                p.Exe = exe;
                p.Title = t;
                Positions.Add(p);
            }
            return p;
        }

        /// <summary>Guarda onde a janela ficou. Devolve falso quando nada mudou (o arraste de
        /// um pixel gravava o arquivo todo a cada solta).</summary>
        public bool RememberPosition(string exe, string device, Rectangle norm)
        {
            return RememberPosition(exe, null, device, norm);
        }

        public bool RememberPosition(string exe, string title, string device, Rectangle norm)
        {
            if (exe == null || device == null || norm.Width <= 0 || norm.Height <= 0) return false;
            Placement p = Slot(exe, title);
            if (p == null) return false;
            if (p.Device != null
                    && string.Equals(p.Device, device, StringComparison.OrdinalIgnoreCase)
                    && Math.Abs(p.R.X - norm.X) < 2 && Math.Abs(p.R.Y - norm.Y) < 2
                    && Math.Abs(p.R.Width - norm.Width) < 2 && Math.Abs(p.R.Height - norm.Height) < 2)
                return false;
            p.Device = device;
            p.R = norm;
            Save();
            return true;
        }

        public void ForgetPosition(string exe)
        {
            Positions.RemoveAll(delegate(Placement p) { return string.Equals(p.Exe, exe, StringComparison.OrdinalIgnoreCase); });
            Save();
        }

        public void ForgetAllPositions()
        {
            Positions.Clear();
            Save();
        }

        public Config(string path)
        {
            _path = path;
            Load();
        }

        public ZoneSet For(string device)
        {
            ZoneSet z;
            if (device != null && Layouts.TryGetValue(device, out z)) return z;
            return new ZoneSet();
        }

        public void Set(string device, ZoneSet z)
        {
            if (device == null) return;
            Layouts[device] = z;
            Save();
        }

        public void PinExe(string exe, string device, int zone)
        {
            Pins.RemoveAll(delegate(Pin p) { return string.Equals(p.Exe, exe, StringComparison.OrdinalIgnoreCase); });
            Pin np = new Pin();
            np.Exe = exe;
            np.Device = device;
            np.Zone = zone;
            Pins.Add(np);
            Save();
        }

        public void Unpin(string exe)
        {
            Pins.RemoveAll(delegate(Pin p) { return string.Equals(p.Exe, exe, StringComparison.OrdinalIgnoreCase); });
            Save();
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                foreach (string line in File.ReadAllLines(_path, Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    if (p.Length >= 5 && p[0] == "LAYOUT")
                    {
                        ZoneSet z = new ZoneSet();
                        z.Type = p[2];
                        int.TryParse(p[3], out z.N);
                        if (z.N < 1) z.N = 1;
                        int g, m;
                        if (int.TryParse(p[4], out g)) z.Gap = g;
                        if (p.Length >= 6 && int.TryParse(p[5], out m)) z.Margin = m;
                        Layouts[p[1]] = z;
                    }
                    else if (p.Length >= 6 && p[0] == "ZONE")
                    {
                        ZoneSet zz;
                        if (!Layouts.TryGetValue(p[1], out zz))
                        {
                            zz = new ZoneSet();
                            zz.Type = "canvas";
                            Layouts[p[1]] = zz;
                        }
                        int zx, zy, zw, zh;
                        if (int.TryParse(p[2], out zx) && int.TryParse(p[3], out zy) && int.TryParse(p[4], out zw) && int.TryParse(p[5], out zh))
                            zz.Canvas.Add(new Rectangle(zx, zy, zw, zh));
                    }
                    else if (p.Length >= 4 && p[0] == "PIN")
                    {
                        Pin pin = new Pin();
                        pin.Exe = p[1];
                        pin.Device = p[2];
                        int.TryParse(p[3], out pin.Zone);
                        Pins.Add(pin);
                    }
                    else if (p.Length >= 7 && p[0] == "POS")
                    {
                        Placement pl = new Placement();
                        pl.Device = p[1];
                        int x, y, w, h;
                        int.TryParse(p[2], out x);
                        int.TryParse(p[3], out y);
                        int.TryParse(p[4], out w);
                        int.TryParse(p[5], out h);
                        pl.R = new Rectangle(x, y, w, h);
                        pl.Exe = p[6];
                        // 1.0.14: coluna do titulo. Arquivo antigo (6 campos) continua valendo
                        if (p.Length >= 8) pl.Title = p[7];
                        else pl.Title = "";
                        if (pl.R.Width > 0 && pl.R.Height > 0) Positions.Add(pl);
                    }
                    else if (p.Length >= 3 && p[0] == "SETTING" && p[1] == "remember")
                    {
                        RememberPositions = p[2] != "0";
                    }
                    else if (p.Length >= 3 && p[0] == "SETTING" && p[1] == "dragsnap")
                    {
                        SnapOnDrag = p[2] != "0";
                    }
                    else if (p.Length >= 3 && p[0] == "SETTING" && p[1] == "lang")
                    {
                        Language = p[2];
                    }
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                List<string> lines = new List<string>();
                foreach (KeyValuePair<string, ZoneSet> kv in Layouts)
                {
                    lines.Add("LAYOUT\t" + kv.Key + "\t" + kv.Value.Type + "\t" + kv.Value.N + "\t" + kv.Value.Gap + "\t" + kv.Value.Margin);
                    foreach (Rectangle r in kv.Value.Canvas)
                        lines.Add("ZONE\t" + kv.Key + "\t" + r.X + "\t" + r.Y + "\t" + r.Width + "\t" + r.Height);
                }
                foreach (Pin p in Pins) lines.Add("PIN\t" + p.Exe + "\t" + p.Device + "\t" + p.Zone);
                foreach (Placement pl in Positions)
                    lines.Add("POS\t" + pl.Device + "\t" + pl.R.X + "\t" + pl.R.Y + "\t" + pl.R.Width + "\t" + pl.R.Height + "\t" + pl.Exe
                        + "\t" + (pl.Title == null ? "" : pl.Title.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ")));
                lines.Add("SETTING\tremember\t" + (RememberPositions ? "1" : "0"));
                lines.Add("SETTING\tdragsnap\t" + (SnapOnDrag ? "1" : "0"));
                lines.Add("SETTING\tlang\t" + (Language.Length == 0 ? Lang.SystemDefault() : Language));
                File.WriteAllLines(_path, lines.ToArray(), Encoding.UTF8);
            }
            catch { }
        }
    }

    internal static class Win32
    {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }

        public delegate bool EnumProc(IntPtr h, IntPtr l);
        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOOWNERZORDER = 0x0200;
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPLACEMENT
        {
            public int length, flags, showCmd;
            public Point ptMinPosition, ptMaxPosition;
            public Rectangle rcNormalPosition;
        }
        [DllImport("user32.dll")] public static extern bool GetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);
        [DllImport("user32.dll")] public static extern bool SetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr OpenProcess(int access, bool inherit, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint tid);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr wp, IntPtr lp);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc cb, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);

        public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
        public const uint EVENT_SYSTEM_MOVESIZEEND = 0x000B;

        private static readonly Dictionary<IntPtr, long> _lastMove = new Dictionary<IntPtr, long>();
        private static int _lastMoveTick;

        /// <summary>Marco do ultimo movimento (arraste ou encaixe) de uma janela. Usado para
        /// guardar a posicao de janelas movidas pelas setas do Windows, teclado ou menus,
        /// que nao dispara arraste nenhum.</summary>
        public static void NoteMove(IntPtr h)
        {
            if (h == IntPtr.Zero) return;
            long now = Environment.TickCount;
            _lastMove[h] = now;
            if (unchecked(now - _lastMoveTick) > 60000 || _lastMove.Count > 400) { _lastMove.Clear(); _lastMoveTick = unchecked((int)now); }
        }

        public static bool MovedSince(IntPtr h, long since)
        {
            long t;
            if (!_lastMove.TryGetValue(h, out t)) return false;
            return t > since;
        }
        public const uint EVENT_SYSTEM_MOVESIZESTART = 0x000A;

        public static Rectangle Rect(IntPtr h)
        {
            RECT r;
            if (!GetWindowRect(h, out r)) return Rectangle.Empty;
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        // bordas invisiveis que o DWM soma ao redor da janela (a area visivel
        // fica alguns pixels dentro do retangulo do GetWindowRect; sem compensar,
        // a janela encaixada sempre deixa uma faixa vazia na direita e embaixo)
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int cb);
        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

        public static Rectangle FrameRect(IntPtr h)
        {
            if (h == IntPtr.Zero) return Rectangle.Empty;
            RECT fr;
            if (DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, out fr, Marshal.SizeOf(typeof(RECT))) == 0)
            {
                Rectangle r = Rectangle.FromLTRB(fr.Left, fr.Top, fr.Right, fr.Bottom);
                if (r.Width > 0 && r.Height > 0) return r;
            }
            return Rect(h);
        }

        private static void FrameMargins(IntPtr h, out int l, out int t, out int r, out int b)
        {
            l = t = r = b = 0;
            RECT wr, fr;
            if (!GetWindowRect(h, out wr)) return;
            if (DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, out fr, Marshal.SizeOf(typeof(RECT))) != 0) return;
            l = fr.Left - wr.Left;
            t = fr.Top - wr.Top;
            r = wr.Right - fr.Right;
            b = wr.Bottom - fr.Bottom;
            if (l < 0) l = 0;
            if (t < 0) t = 0;
            if (r < 0) r = 0;
            if (b < 0) b = 0;
            if (l > 64) l = 0;
            if (t > 64) t = 0;
            if (r > 64) r = 0;
            if (b > 64) b = 0;
        }

        // z = area VISIVEL desejada: expande o retangulo da janela pelas bordas
        // invisiveis para que o desenho dela encoste exatamente na zona
        public static bool Snap(IntPtr h, Rectangle z)
        {
            if (h == IntPtr.Zero) return false;
            if (!IsWindow(h)) return false;     // fechada entre a listagem e agora
            bool zoomed = IsZoomed(h);
            if (zoomed)
            {
                // janela maximizada: desmaximiza pelo placement (sincrono). ShowWindow(SW_RESTORE)
                // e' assincrono e o SetWindowPos seguinte caia na moldura maximizada.
                WINDOWPLACEMENT wp = new WINDOWPLACEMENT();
                wp.length = Marshal.SizeOf(typeof(WINDOWPLACEMENT));
                if (GetWindowPlacement(h, ref wp))
                {
                    wp.showCmd = 1;                     // SW_SHOWNORMAL
                    SetWindowPlacement(h, ref wp);
                }
                else ShowWindow(h, 9);
            }
            int l, t, r, b;
            FrameMargins(h, out l, out t, out r, out b);
            bool ok = SetWindowPos(h, IntPtr.Zero, z.X - l, z.Y - t, z.Width + l + r, z.Height + t + b, SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            int err = Marshal.GetLastWin32Error();
            Program.Log("  setpos ok=" + ok + " err=" + err + " zoomed=" + zoomed + " bordas=" + l + "," + t + "," + r + "," + b);
            if (!ok) return false;
            if (!IsWindow(h)) return false;
            // o SetWindowPos pode ser aceito e a janela ainda estar no meio do caminho (o
            // Chrome reencaixa sozinho): quem chama confere de novo no proximo tick
            Rectangle cur = Win32.FrameRect(h);
            if (cur.IsEmpty) return false;
            return Math.Abs(cur.X - z.X) < 6 && Math.Abs(cur.Y - z.Y) < 6;
        }

        // passo da animacao: move a moldura da janela sem mexer no foco nem forcar repintura
        public static void ShowFrame(IntPtr h, Rectangle frame)
        {
            if (h == IntPtr.Zero || frame.IsEmpty) return;
            int l, t, r, b;
            RECT wr, fr;
            if (!GetWindowRect(h, out wr)) return;
            if (DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, out fr, Marshal.SizeOf(typeof(RECT))) != 0) fr = wr;
            l = fr.Left - wr.Left; t = fr.Top - wr.Top;
            r = wr.Right - fr.Right; b = wr.Bottom - fr.Bottom;
            if (l < 0 || l > 64) l = 0;
            if (t < 0 || t > 64) t = 0;
            if (r < 0 || r > 64) r = 0;
            if (b < 0 || b > 64) b = 0;
            SetWindowPos(h, IntPtr.Zero, frame.X - l, frame.Y - t, frame.Width + l + r, frame.Height + t + b,
                SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER | 0x0010);
        }

        // cache do nome do exe por PID: abrir o processo a cada janela a cada tick
        // deixava a thread da UI ocupada e travava o gancho do mouse
        private static readonly Dictionary<uint, string> _exeByPid = new Dictionary<uint, string>();
        private static int _exeCacheTick;
        private static int _myPid = -1;

        public static void ClearExeCache()
        {
            try { lock (_exeByPid) { _exeByPid.Clear(); _exeCacheTick = Environment.TickCount; } }
            catch { }
        }

        public static string ExeOf(IntPtr hwnd)
        {
            try
            {
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return "";
                string cached;
                lock (_exeByPid)
                {
                    if (unchecked(Environment.TickCount - _exeCacheTick) > 60000) { _exeByPid.Clear(); _exeCacheTick = Environment.TickCount; }
                    if (_exeByPid.TryGetValue(pid, out cached)) return cached;
                }
                string name = "";
                IntPtr p = OpenProcess(0x1000, false, pid);
                if (p != IntPtr.Zero)
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder(1024);
                        int size = sb.Capacity;
                        if (QueryFullProcessImageName(p, 0, sb, ref size)) name = Path.GetFileName(sb.ToString());
                    }
                    finally { CloseHandle(p); }
                }
                lock (_exeByPid)
                {
                    if (_exeByPid.Count > 400) _exeByPid.Clear();
                    _exeByPid[pid] = name;
                }
                return name;
            }
            catch { return ""; }
        }

        public static bool IsCandidate(IntPtr h)
        {
            if (h == IntPtr.Zero) return false;
            if (!IsWindowVisible(h)) return false;
            if (GetWindow(h, 4) != IntPtr.Zero) return false;
            if ((GetWindowLong(h, -20) & 0x80) != 0) return false;
            StringBuilder c = new StringBuilder(256);
            GetClassName(h, c, 256);
            string cls = c.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Windows.UI.Core.CoreWindow") return false;
            if (GetWindowTextLength(h) == 0) return false;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if (_myPid < 0) _myPid = System.Diagnostics.Process.GetCurrentProcess().Id;
            if (pid == (uint)_myPid) return false;
            return true;
        }

        /// <summary>Titulo da janela (o que aparece na barra de tarefas). Usado para separar
        /// duas janelas do mesmo programa na memoria de posicao.</summary>
        public static string Title(IntPtr h)
        {
            if (h == IntPtr.Zero) return "";
            int n = GetWindowTextLength(h);
            if (n <= 0) return "";
            StringBuilder sb = new StringBuilder(n + 2);
            GetWindowText(h, sb, sb.Capacity);
            return sb.ToString().Trim();
        }

    }

    internal class Overlay : Form
    {
        public const int ModePick = 0;
        public const int ModeDrag = 1;
        public const int ModeEdit = 2;

        private readonly List<Mon> _mons;
        private readonly Config _cfg;
        private readonly int _mode;
        private int _hoverZone = -1;
        private Mon _hoverMon;
        private Rectangle _hoverRect = Rectangle.Empty;
        // janela arrastada: so' junta zonas se ela ja' estava encaixada na zona de partida
        private Rectangle _dragWinRect = Rectangle.Empty;
        private Point _appliedPt = new Point(int.MinValue, int.MinValue);
        private bool _redraw = true;
        private int _lastRender = Environment.TickCount - 100;
        private readonly List<Rectangle> _zones = new List<Rectangle>();
        // zonas calculadas uma vez por overlay: recalcular a cada movimento do mouse
        // custava caro dentro do gancho de mouse
        private readonly Dictionary<string, List<Rectangle>> _zoneCache = new Dictionary<string, List<Rectangle>>();
        private Bitmap _bmp;
        public Bitmap Frost;

        // camada unica (pick/editor) ou dividida no arraste: _base = veu + contorno de todas
        // as zonas, _hot = so a zona ativa (janela pequena, pinta em ~1/3 do tempo)
        public const int KindNormal = 0, KindBase = 1, KindHot = 2;
        public int Kind = KindNormal;
        private int _hotIndex;
        // zona ativa no arraste: retangulo estoavel e o passo da animacao (0 = parada)
        private Rectangle _hotTarget = Rectangle.Empty;
        private double _hotL, _hotT, _hotW, _hotH;
        private int _hotStep, _hotFrames;
        private bool _hotVisible;

        /// <summary>Fotografa a tela antes de abrir o overlay (vira o vidro fosco).</summary>
        public static Bitmap Shoot()
        {
            try { return Draw.BlurShot(SystemInformation.VirtualScreen, 18); } catch { return null; }
        }
        private static readonly Font _fBig = new Font("Segoe UI", 26f, FontStyle.Bold);
        private static readonly Font _fMid = new Font("Segoe UI", 18f, FontStyle.Bold);
        private static readonly Font _fNum = new Font("Segoe UI", 14f, FontStyle.Bold);
        private static readonly Font _fHelp = new Font("Segoe UI", 13f);
        private Point _editOrigin;
        private Rectangle _rubber = Rectangle.Empty;
        private int _dragKind;                 // 0 nada, 1 nova zona, 2 mover, 3 redimensionar
        private int _sel = -1;                 // zona selecionada
        private int _handle;                   // 0 NW, 1 N, 2 NE, 3 E, 4 SE, 5 S, 6 SW, 7 W
        private Point _grabPt;
        private Rectangle _grabRect;
        private readonly List<List<Rectangle>> _undo = new List<List<Rectangle>>();
        private Rectangle _btnSave, _btnUndo, _btnClear, _btnNew;
        private const int HandleSize = 22;
        private const int MinZone = 80;
        public Rectangle EditBounds = Rectangle.Empty;
        public event Action<Mon, Rectangle> Picked;
        public event Action<List<Rectangle>> Edited;

        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] private struct BLENDFUNC { public byte op, flags, alpha, format; }
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")] private static extern void CopyMemory(IntPtr dst, IntPtr src, IntPtr len);
        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pdst, ref SIZE size, IntPtr src, ref POINT psrc, int key, ref BLENDFUNC blend, int flags);

        public Overlay(List<Mon> mons, Config cfg, int mode)
        {
            _mons = mons;
            _cfg = cfg;
            _mode = mode;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            TopMost = true;
            KeyPreview = true;
            BackColor = Color.Black;
        }

        protected override bool ShowWithoutActivation { get { return _mode == ModeDrag; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80000 | 0x80;
                // com o overlay fora do Alt+Tab, ele nunca vira a "janela ativa" (o que faria
                // o encaixe por atalho mover o veu em vez da janela de verdade)
                if (_mode == ModeDrag) cp.ExStyle |= 0x20 | 0x08000000 | 0x80;
                return cp;
            }
        }

        public void SetZones(List<Rectangle> zs)
        {
            _zones.Clear();
            _zones.AddRange(zs);
        }

        public int ZoneCount { get { return _zones.Count; } }

        private List<Rectangle> ZonesOf(Mon m)
        {
            if (m == null) return new List<Rectangle>();
            List<Rectangle> zs;
            if (_zoneCache.TryGetValue(m.Device, out zs)) return zs;
            zs = _cfg.For(m.Device).Compute(m.Bounds);
            _zoneCache[m.Device] = zs;
            return zs;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _zoneCache.Clear();
                if (_bmp != null) { _bmp.Dispose(); _bmp = null; }
                ReleaseDib();
            }
            base.Dispose(disposing);
        }

        public Point InitialHover = Point.Empty;

        /// <summary>Janela arrastada, para a zona ativa crescer a partir do canto mais proximo dela.</summary>
        public Rectangle DragWin = Rectangle.Empty;

        public bool HotVisible { get { return _hotVisible; } }

        /// <summary>Esconde a zona ativa (saiu de todas as zonas).</summary>
        public void HideHot()
        {
            _hotVisible = false;
            _hotTarget = Rectangle.Empty;
            _hotStep = 0;
            if (Visible) Visible = false;
        }

        /// <summary>Mostra a zona ativa no alvo, crescendo a partir do canto da zona mais perto
        /// da janela arrastada. A animacao continua no StepHot, fora do gancho do mouse.</summary>
        public void ShowHot(Rectangle target, int fromCorner)
        {
            if (target.IsEmpty) { HideHot(); return; }
            _hotTarget = target;
            _hotFrames = 0;
            if (!_hotVisible || _hotStep == 0)
            {
                // canto de ancoragem: 0 NW, 1 NE, 2 SW, 3 SE
                int x0 = (fromCorner == 1 || fromCorner == 3) ? target.Right : target.Left;
                int y0 = (fromCorner >= 2) ? target.Bottom : target.Top;
                int w0 = Math.Max(22, (int)(target.Width * 0.12));
                int h0 = Math.Max(22, (int)(target.Height * 0.12));
                int x1 = (fromCorner == 1 || fromCorner == 3) ? x0 - w0 : x0;
                int y1 = (fromCorner >= 2) ? y0 - h0 : y0;
                _hotL = x1; _hotT = y1; _hotW = w0; _hotH = h0;
                _hotStep = 1;
                PlaceHot();
            }
            else _hotStep = 1;
        }

        /// <summary>Um passo da animacao da zona ativa. Devolve verdadeiro enquanto anima.</summary>
        public bool StepHot()
        {
            if (_hotStep == 0) return false;
            _hotFrames++;
            double w = _hotTarget.Width, h = _hotTarget.Height;
            if (_hotFrames > 2) { _hotL = _hotTarget.X; _hotT = _hotTarget.Y; _hotW = w; _hotH = h; }
            else
            {
                double e = _hotFrames >= 2 ? 0.80 : 0.55;
                _hotW += (w - _hotW) * e;
                _hotH += (h - _hotH) * e;
                // o canto ancorado fica parado: a zona "puxa" para o lugar final
                if (_hotL + _hotW / 2 < _hotTarget.X + w / 2) _hotL = _hotTarget.X;
                else _hotL = _hotTarget.Right - _hotW;
                if (_hotT + _hotH / 2 < _hotTarget.Y + h / 2) _hotT = _hotTarget.Y;
                else _hotT = _hotTarget.Bottom - _hotH;
            }
            PlaceHot();
            if (_hotFrames < 3) return true;
            _hotStep = 0;
            return false;
        }

        /// <summary>Retangulo atual da zona ativa (animado).</summary>
        public Rectangle HotRect
        {
            get { return new Rectangle((int)Math.Round(_hotL), (int)Math.Round(_hotT), Math.Max(1, (int)Math.Round(_hotW)), Math.Max(1, (int)Math.Round(_hotH))); }
        }

        private void PlaceHot()
        {
            Rectangle r = HotRect;
            r.Inflate(46, 46);
            r.Intersect(SystemInformation.VirtualScreen);
            if (r.IsEmpty) return;
            if (r != Bounds) { SetArea(r); _redraw = false; }
            if (!_hotVisible)
            {
                _hotVisible = true;
                // acima das demais janelas sem roubar o foco do arraste
                Win32.ShowWindow(Handle, 8);
                Win32.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040);
            }
            if (ReadyForHover) Render();
        }

        public bool DragMode { get { return _mode == ModeDrag; } }

        public void LogZones()
        {
            foreach (Mon m in _mons)
            {
                List<Rectangle> zs = ZonesOf(m);
                string s = "zonas " + m.Device + " " + m.Bounds + " n=" + zs.Count;
                for (int i = 0; i < zs.Count; i++) s += " [" + zs[i].X + "," + zs[i].Y + "," + zs[i].Width + "," + zs[i].Height + "]";
                s += " win=" + _dragWinRect;
                Program.Log(s);
            }
        }

        // no maximo um quadro de zona a cada 24 ms: o arraste flui e nao vira fila de pinturas
        public bool ReadyForHover { get { return _mode != ModeDrag || Environment.TickCount - _lastRender >= 8; } }

        /// <summary>Area desenhada. No arraste e' so' o monitor do cursor: pintar a tela
        /// virtual inteira custava ~160 ms por atualizacao e travava o movimento.</summary>
        public void SetArea(Rectangle r)
        {
            if (r.IsEmpty || r == Bounds) return;
            Bounds = r;
            if (_bmp != null && (_bmp.Width != r.Width || _bmp.Height != r.Height)) { _bmp.Dispose(); _bmp = null; }
            ReleaseDib();
            _redraw = true;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Kind == KindHot) return;            // a camada quente so' aparece quando ha' zona
            if (!InitialHover.IsEmpty) { PrimeHover(InitialHover); InitialHover = Point.Empty; }
            Render();
        }

        // calcula a zona sob o ponto sem desenhar (o desenho fica para o Render seguinte)
        public void PrimeHover(Point screenPt)
        {
            ComputeHover(screenPt);
        }

        private Point Clamp(Point p)
        {
            if (EditBounds.IsEmpty) return p;
            int x = Math.Max(EditBounds.Left, Math.Min(EditBounds.Right - 1, p.X));
            int y = Math.Max(EditBounds.Top, Math.Min(EditBounds.Bottom - 1, p.Y));
            return new Point(x, y);
        }

        public void SetHover(Point screenPt)
        {
            if (_mode == ModeEdit) return;
            // zona sob o cursor continuou a mesma: nada muda na tela, nem ha' do que repintar
            bool compute = _mode != ModeDrag || screenPt != _appliedPt;
            if (!compute && !_redraw) return;
            _appliedPt = screenPt;
            bool changed = ComputeHover(screenPt);
            _redraw = false;
            // zona igual: nada muda na tela (repintar a superficie inteira a cada movimento
            // do mouse era o que deixava o arraste travado)
            if (!changed) return;
            if (Kind == KindHot) return;    // a camada quente e' animada pelo App (ShowHot/StepHot)
            Render();
        }

        private bool ComputeHover(Point screenPt)
        {
            if (_mode == ModeEdit) return false;
            Mon mm = null;
            int zi = -1;
            Rectangle zr = Rectangle.Empty;
            List<Rectangle> zs = null;
            foreach (Mon m in _mons)
            {
                if (!m.Bounds.Contains(screenPt)) continue;
                zs = ZonesOf(m);
                for (int i = 0; i < zs.Count; i++)
                {
                    if (zs[i].Contains(screenPt)) { zi = i; zr = zs[i]; break; }
                }
                mm = m;
                break;
            }
            if (_mode == ModeDrag)
            {
                // uma zona por vez: juntar zonas (o antigo SpanRect) fazia a janela cair
                // em duas zonas quando o cursor passava de uma para a outra
                if (zi < 0) { zr = Rectangle.Empty; mm = null; }
            }
            bool changed = zi != _hoverZone || mm != _hoverMon || zr != _hoverRect;
            _hoverZone = zi;
            _hoverMon = mm;
            _hoverRect = zr;
            _hotIndex = zi;
            return changed;
        }

        public bool Hovered(out Mon m, out Rectangle rect)
        {
            m = _hoverMon;
            rect = _hoverRect;
            return _hoverZone >= 0 && _hoverMon != null && !_hoverRect.IsEmpty;
        }

        public void CommitHover()
        {
            Mon m;
            Rectangle r;
            if (Hovered(out m, out r) && Picked != null) Picked(m, r);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (_mode != ModeEdit) return;
            EditDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_mode == ModeEdit) { EditMove(); return; }
            SetHover(Cursor.Position);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_mode != ModeEdit) return;
            EditUp();
        }

        // ---------- editor de zonas (ModeEdit) ----------
        private void EditDown(MouseEventArgs e)
        {
            Point pt = Clamp(Cursor.Position);
            if (e.Button == MouseButtons.Right)
            {
                int ri = ZoneAt(pt);
                if (ri >= 0)
                {
                    PushUndo();
                    _zones.RemoveAt(ri);
                    if (_sel >= _zones.Count) _sel = _zones.Count - 1;
                    Render();
                }
                else if (_sel >= 0) { _sel = -1; Render(); }
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            if (_btnSave.Contains(pt)) { SaveEdit(); return; }
            if (_btnNew.Contains(pt)) { AddZone(); return; }
            if (_btnUndo.Contains(pt)) { Undo(); return; }
            if (_btnClear.Contains(pt))
            {
                if (_zones.Count > 0) { PushUndo(); _zones.Clear(); _sel = -1; Render(); }
                return;
            }

            if (_sel >= 0 && _sel < _zones.Count)
            {
                int hh = HitHandle(_zones[_sel], pt);
                if (hh >= 0) { PushUndo(); _dragKind = 3; _handle = hh; _grabPt = pt; _grabRect = _zones[_sel]; return; }
            }

            int zi = ZoneAt(pt);
            if (zi >= 0)
            {
                _sel = zi;
                PushUndo();
                _dragKind = 2; _grabPt = pt; _grabRect = _zones[zi];
                Render();
                return;
            }

            _sel = -1;
            _editOrigin = pt;
            _rubber = new Rectangle(pt, Size.Empty);
            _dragKind = 1;
            Render();
        }

        private void EditMove()
        {
            if (_dragKind == 0) return;
            Point pt = Clamp(Cursor.Position);
            bool free = (Control.ModifierKeys & Keys.Alt) != 0;
            if (_dragKind == 1)
            {
                _rubber = Rectangle.FromLTRB(Math.Min(_editOrigin.X, pt.X), Math.Min(_editOrigin.Y, pt.Y), Math.Max(_editOrigin.X, pt.X), Math.Max(_editOrigin.Y, pt.Y));
                if (!free && _rubber.Width >= MinZone && _rubber.Height >= MinZone) _rubber = SnapRect(_rubber, -1);
                Render();
                return;
            }
            if (_sel < 0 || _sel >= _zones.Count) return;
            if (_dragKind == 2)
            {
                Rectangle r = new Rectangle(_grabRect.X + pt.X - _grabPt.X, _grabRect.Y + pt.Y - _grabPt.Y, _grabRect.Width, _grabRect.Height);
                r = KeepInBounds(r);
                if (!free) r = SnapRect(r, _sel);
                _zones[_sel] = r;
                Render();
                return;
            }
            // 3: redimensionar por uma das 8 alcas
            Rectangle g0 = _grabRect;
            int l = g0.Left, t = g0.Top, rr = g0.Right, b = g0.Bottom;
            bool hasL = _handle == 0 || _handle == 6 || _handle == 7;
            bool hasR = _handle == 2 || _handle == 3 || _handle == 4;
            bool hasT = _handle == 0 || _handle == 1 || _handle == 2;
            bool hasB = _handle == 4 || _handle == 5 || _handle == 6;
            if (hasL) l = pt.X;
            if (hasR) rr = pt.X;
            if (hasT) t = pt.Y;
            if (hasB) b = pt.Y;
            if (!free) SnapEdges(ref l, ref t, ref rr, ref b, hasL, hasR, hasT, hasB, _sel);
            if (hasL && l > rr - MinZone) l = rr - MinZone;
            if (hasR && rr < l + MinZone) rr = l + MinZone;
            if (hasT && t > b - MinZone) t = b - MinZone;
            if (hasB && b < t + MinZone) b = t + MinZone;
            l = Math.Max(EditBounds.Left, l);
            t = Math.Max(EditBounds.Top, t);
            rr = Math.Min(EditBounds.Right, rr);
            b = Math.Min(EditBounds.Bottom, b);
            if (rr - l < 2 || b - t < 2) return;
            _zones[_sel] = Rectangle.FromLTRB(l, t, rr, b);
            Render();
        }

        private void EditUp()
        {
            if (_dragKind == 0) return;
            int kind = _dragKind;
            _dragKind = 0;
            if (kind == 1)
            {
                Rectangle rb = _rubber;
                _rubber = Rectangle.Empty;
                if (rb.Width >= MinZone && rb.Height >= MinZone)
                {
                    PushUndo();
                    _zones.Add(rb);
                    _sel = _zones.Count - 1;
                }
                Render();
                return;
            }
            if (_sel >= 0 && _sel < _zones.Count && _zones[_sel] == _grabRect && _undo.Count > 0)
                _undo.RemoveAt(_undo.Count - 1);
            Render();
        }

        private void EditKey(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { SaveEdit(); return; }
            if (e.Control && (e.KeyCode == Keys.Z || e.KeyCode == Keys.Y)) { Undo(); return; }
            if (e.Control && (e.KeyCode == Keys.D || e.KeyCode == Keys.N)) { AddZone(); return; }
            if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
            {
                if (_sel >= 0 && _sel < _zones.Count)
                {
                    PushUndo();
                    _zones.RemoveAt(_sel);
                    if (_sel >= _zones.Count) _sel = _zones.Count - 1;
                    Render();
                }
                return;
            }
            bool left = e.KeyCode == Keys.Left, right = e.KeyCode == Keys.Right;
            bool up = e.KeyCode == Keys.Up, down = e.KeyCode == Keys.Down;
            if (!left && !right && !up && !down) return;
            if (_sel < 0 || _sel >= _zones.Count)
            {
                _sel = ZoneAt(Cursor.Position);
                if (_sel >= 0) Render();
                return;
            }
            int step = e.Shift ? 1 : 10;
            Rectangle z = _zones[_sel];
            if (e.Control)
            {
                if (right) z.Width += step;
                if (left) { z.Width -= step; if (z.Width < MinZone) z.Width = MinZone; }
                if (down) z.Height += step;
                if (up) { z.Height -= step; if (z.Height < MinZone) z.Height = MinZone; }
            }
            else
            {
                if (left) z.X -= step;
                if (right) z.X += step;
                if (up) z.Y -= step;
                if (down) z.Y += step;
            }
            z = KeepInBounds(z);
            PushUndo();
            _zones[_sel] = z;
            Render();
        }

        // cria uma zona: copia a selecionada ou nasce no meio da tela
        private void AddZone()
        {
            PushUndo();
            Rectangle zone;
            if (_sel >= 0 && _sel < _zones.Count)
            {
                zone = _zones[_sel];
                zone.Offset(56, 56);
            }
            else
            {
                Rectangle b = EditBounds.IsEmpty ? new Rectangle(Cursor.Position.X - 480, Cursor.Position.Y - 320, 960, 640) : EditBounds;
                zone = new Rectangle(b.X + b.Width / 4, b.Y + b.Height / 5, b.Width / 3, b.Height * 3 / 5);
            }
            if (zone.Width < MinZone) zone.Width = MinZone;
            if (zone.Height < MinZone) zone.Height = MinZone;
            _zones.Add(KeepInBounds(zone));
            _sel = _zones.Count - 1;
            Render();
        }

        private void SaveEdit()
        {
            if (Edited != null) Edited(new List<Rectangle>(_zones));
            Close();
        }

        private int ZoneAt(Point p)
        {
            for (int i = _zones.Count - 1; i >= 0; i--) if (_zones[i].Contains(p)) return i;
            return -1;
        }

        private static Rectangle[] HandleRects(Rectangle r)
        {
            int h = HandleSize, o = h / 2;
            int cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
            return new Rectangle[]
            {
                new Rectangle(r.Left - o, r.Top - o, h, h),
                new Rectangle(cx - o, r.Top - o, h, h),
                new Rectangle(r.Right - o, r.Top - o, h, h),
                new Rectangle(r.Right - o, cy - o, h, h),
                new Rectangle(r.Right - o, r.Bottom - o, h, h),
                new Rectangle(cx - o, r.Bottom - o, h, h),
                new Rectangle(r.Left - o, r.Bottom - o, h, h),
                new Rectangle(r.Left - o, cy - o, h, h)
            };
        }

        private static int HitHandle(Rectangle r, Point p)
        {
            Rectangle[] hs = HandleRects(r);
            for (int i = 0; i < hs.Length; i++) if (hs[i].Contains(p)) return i;
            return -1;
        }

        private Rectangle KeepInBounds(Rectangle r)
        {
            if (EditBounds.IsEmpty) return r;
            int w = Math.Min(Math.Max(1, r.Width), EditBounds.Width);
            int h = Math.Min(Math.Max(1, r.Height), EditBounds.Height);
            int x = Math.Max(EditBounds.Left, Math.Min(EditBounds.Right - w, r.X));
            int y = Math.Max(EditBounds.Top, Math.Min(EditBounds.Bottom - h, r.Y));
            return new Rectangle(x, y, w, h);
        }

        private void Candidates(bool vertical, int skip, List<int> list)
        {
            int a = vertical ? EditBounds.Left : EditBounds.Top;
            int b = vertical ? EditBounds.Right : EditBounds.Bottom;
            int d = b - a;
            list.Add(a); list.Add(b); list.Add(a + d / 2); list.Add(a + d / 3); list.Add(a + 2 * d / 3);
            for (int i = 0; i < _zones.Count; i++)
            {
                if (i == skip) continue;
                Rectangle z = _zones[i];
                if (vertical) { list.Add(z.Left); list.Add(z.Right); list.Add(z.Left + z.Width / 2); }
                else { list.Add(z.Top); list.Add(z.Bottom); list.Add(z.Top + z.Height / 2); }
            }
        }

        private static int Nearest(int v, List<int> targets, int tol)
        {
            int best = v, bd = tol + 1;
            for (int i = 0; i < targets.Count; i++)
            {
                int ad = Math.Abs(targets[i] - v);
                if (ad < bd) { bd = ad; best = targets[i]; }
            }
            return best;
        }

        private Rectangle SnapRect(Rectangle r, int skip)
        {
            const int tol = 14;
            List<int> xs = new List<int>(), ys = new List<int>();
            Candidates(true, skip, xs);
            Candidates(false, skip, ys);
            int sl = Nearest(r.Left, xs, tol), sr = Nearest(r.Right, xs, tol);
            int bl = Math.Abs(sl - r.Left), br = Math.Abs(sr - r.Right);
            int dx = 0;
            if (bl <= tol && (br > tol || bl <= br)) dx = sl - r.Left;
            else if (br <= tol) dx = sr - r.Right;
            int st = Nearest(r.Top, ys, tol), sb = Nearest(r.Bottom, ys, tol);
            int bt = Math.Abs(st - r.Top), bb = Math.Abs(sb - r.Bottom);
            int dy = 0;
            if (bt <= tol && (bb > tol || bt <= bb)) dy = st - r.Top;
            else if (bb <= tol) dy = sb - r.Bottom;
            return Layouts.FlushToArea(EditBounds, KeepInBounds(new Rectangle(r.X + dx, r.Y + dy, r.Width, r.Height)));
        }

        private void SnapEdges(ref int l, ref int t, ref int r, ref int b, bool left, bool right, bool top, bool bottom, int skip)
        {
            List<int> xs = new List<int>(), ys = new List<int>();
            Candidates(true, skip, xs);
            Candidates(false, skip, ys);
            if (left) l = Nearest(l, xs, 12);
            if (right) r = Nearest(r, xs, 12);
            if (top) t = Nearest(t, ys, 12);
            if (bottom) b = Nearest(b, ys, 12);
        }

        private void PushUndo()
        {
            _undo.Add(new List<Rectangle>(_zones));
            if (_undo.Count > 40) _undo.RemoveAt(0);
        }

        private void Undo()
        {
            if (_undo.Count == 0) return;
            List<Rectangle> last = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            _zones.Clear();
            _zones.AddRange(last);
            if (_sel >= _zones.Count) _sel = _zones.Count - 1;
            Render();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (_mode != ModePick) return;
            SetHover(Cursor.Position);
            CommitHover();
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); return; }
            if (_mode == ModeEdit) { EditKey(e); return; }
            int n = (int)e.KeyCode - (int)Keys.D1;
            if (n >= 0 && n <= 8)
            {
                Point c = Cursor.Position;
                foreach (Mon m in _mons)
                {
                    if (!m.Bounds.Contains(c)) continue;
                    List<Rectangle> zs = ZonesOf(m);
                    if (n < zs.Count && Picked != null) Picked(m, zs[n]);
                    break;
                }
                Close();
            }
        }

        private void Render()
        {
            Stopwatch swR = Stopwatch.StartNew();
            Rectangle vs = Bounds;
            if (vs.Width <= 0 || vs.Height <= 0) return;
            if (Kind == KindHot) { RenderHot(vs, swR); return; }
            try
            {
                // reaproveita a superficie: alocar 25 MB a cada quadro gerava pausas
                if (_bmp == null || _bmp.Width != vs.Width || _bmp.Height != vs.Height)
                {
                    if (_bmp != null) _bmp.Dispose();
                    _bmp = new Bitmap(vs.Width, vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                long tDraw = swR.ElapsedMilliseconds;
                using (Graphics g = Graphics.FromImage(_bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    if (Frost != null)
                    {
                        // vidro fosco: o que esta atras vira um borrao suave (sem apagar de vez)
                        Draw.DrawFrostAlpha(g, Frost, new Rectangle(0, 0, vs.Width, vs.Height), 0.74f);
                        using (SolidBrush dim = new SolidBrush(_mode == ModeEdit ? Color.FromArgb(112, 6, 4, 14) : Color.FromArgb(128, 4, 3, 10)))
                            g.FillRectangle(dim, 0, 0, vs.Width, vs.Height);
                    }
                    else
                    {
                        g.Clear(_mode == ModeEdit ? Color.FromArgb(110, 0, 0, 0)
                              : (_mode == ModeDrag ? Color.FromArgb(64, 5, 4, 14) : Color.FromArgb(130, 0, 0, 0)));
                    }
                    if (_mode == ModeEdit)
                    {
                        RenderEdit(g, vs);
                    }
                    else
                    {
                        RenderZones(g, vs);
                    }
                }
                Push(_bmp, vs);
                _lastRender = Environment.TickCount;
                if (swR.ElapsedMilliseconds > 80)
                    Program.Log("render lento draw=" + tDraw + " push=" + (swR.ElapsedMilliseconds - tDraw) + " total=" + swR.ElapsedMilliseconds);
            }
            catch (Exception ex) { Program.Log("render err " + ex.Message); }
        }

        /// <summary>Camada quente: so' a zona ativa, o resto transparente. Como a janela e' do tamanho
        /// da zona (~1/3 da tela), o envio custa ~30 ms em vez de ~80.</summary>
        private void RenderHot(Rectangle vs, Stopwatch swR)
        {
            Rectangle hr = HotRect;
            if (hr.IsEmpty) return;
            try
            {
                if (_bmp == null || _bmp.Width != vs.Width || _bmp.Height != vs.Height)
                {
                    if (_bmp != null) _bmp.Dispose();
                    _bmp = new Bitmap(vs.Width, vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                long tDraw = swR.ElapsedMilliseconds;
                using (Graphics g = Graphics.FromImage(_bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    Rectangle ur = new Rectangle(hr.X - vs.X, hr.Y - vs.Y, hr.Width, hr.Height);
                    DrawZone(g, ur, _hotIndex, true, true);
                    using (GraphicsPath p = Draw.Round(ur, 18))
                    using (Pen glow = new Pen(Color.FromArgb(70, 180, 140, 255), 8f)) g.DrawPath(glow, p);
                    using (GraphicsPath p = Draw.Round(ur, 18))
                    using (Pen p2 = new Pen(Color.White, 3f)) g.DrawPath(p2, p);
                }
                Push(_bmp, vs);
                _lastRender = Environment.TickCount;
                if (swR.ElapsedMilliseconds > 45)
                    Program.Log("hot lento " + vs.Width + "x" + vs.Height + " draw=" + tDraw + " total=" + swR.ElapsedMilliseconds);
            }
            catch (Exception ex) { Program.Log("hot err " + ex.Message); }
        }

        private void RenderZones(Graphics g, Rectangle vs)
        {
            foreach (Mon m in _mons)
            {
                if (!m.Bounds.IntersectsWith(vs)) continue;
                List<Rectangle> zs = ZonesOf(m);
                for (int i = 0; i < zs.Count; i++)
                {
                    Rectangle z = zs[i];
                    Rectangle r = new Rectangle(z.X - vs.X, z.Y - vs.Y, z.Width, z.Height);
                    bool hot = Kind != KindBase && m == _hoverMon && !_hoverRect.IsEmpty && _hoverRect.Contains(z);
                    DrawZone(g, r, i, hot, false);
                }
            }
            if (Kind == KindBase) return;
            if (_hoverMon != null && !_hoverRect.IsEmpty)
            {
                Rectangle ur = new Rectangle(_hoverRect.X - vs.X, _hoverRect.Y - vs.Y, _hoverRect.Width, _hoverRect.Height);
                using (GraphicsPath p = Draw.Round(ur, 18))
                using (Pen glow = new Pen(Color.FromArgb(70, 180, 140, 255), 8f)) g.DrawPath(glow, p);
                using (GraphicsPath p = Draw.Round(ur, 18))
                using (Pen p2 = new Pen(Color.White, 3f)) g.DrawPath(p2, p);
            }
        }

        /// <summary>Desenha uma zona (preenchimento, borda, brilho e numero). Na camada quente o
        /// numero vai opaco, cobrindo o numero pequeno que a camada de baixo desenhou.</summary>
        private void DrawZone(Graphics g, Rectangle r, int index, bool hot, bool solidChip)
        {
                    bool inChip = solidChip && hot;
                    int rad = Math.Min(20, Math.Min(r.Width, r.Height) / 4);
                    Rectangle grad = new Rectangle(r.X, r.Y, Math.Max(2, r.Width), Math.Max(2, r.Height));
                    using (GraphicsPath p = Draw.Round(r, rad))
                    {
                        using (LinearGradientBrush b = new LinearGradientBrush(grad,
                                hot ? Color.FromArgb(58, 132, 78, 255) : Color.FromArgb(18, 255, 255, 255),
                                hot ? Color.FromArgb(94, 82, 32, 218) : Color.FromArgb(6, 255, 255, 255), 90f))
                            g.FillPath(b, p);
                        using (LinearGradientBrush bp = new LinearGradientBrush(grad,
                                hot ? Color.FromArgb(250, 255, 255, 255) : Color.FromArgb(168, 214, 232, 255),
                                hot ? Color.FromArgb(220, 190, 150, 255) : Color.FromArgb(96, 160, 190, 255), 90f))
                        using (Pen pen = new Pen(bp, hot ? 3f : 1.7f)) g.DrawPath(pen, p);
                    }
                    // brilho de vidro no topo
                    Rectangle sheen = new Rectangle(r.X + rad, r.Y + 2, Math.Max(2, r.Width - rad * 2), 10);
                    if (sheen.Width > 6 && r.Height > 24)
                    {
                        using (GraphicsPath sp = Draw.Round(sheen, 5))
                        using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(sheen.X, sheen.Y, sheen.Width, 12), Color.FromArgb(hot ? 130 : 54, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                            g.FillPath(sb, sp);
                    }
                    // numero em chip de vidro
                    int d = hot ? 78 : 58;
                    if (r.Width > d + 20 && r.Height > d + 20)
                    {
                        Rectangle chip = new Rectangle(r.X + (r.Width - d) / 2, r.Y + (r.Height - d) / 2, d, d);
                        using (GraphicsPath cp = new GraphicsPath())
                        {
                            cp.AddEllipse(chip);
                            using (LinearGradientBrush cb = new LinearGradientBrush(new Rectangle(chip.X, chip.Y, d, d + 1),
                                    Color.FromArgb(inChip || hot ? 255 : 150, 12, 10, 26), Color.FromArgb(inChip || hot ? 245 : 110, 34, 22, 60), 90f))
                                g.FillPath(cb, cp);
                            using (Pen pen = new Pen(Color.FromArgb(hot ? 235 : 130, 255, 255, 255), hot ? 2.4f : 1.4f)) g.DrawPath(pen, cp);
                        }
                        Font f = hot ? _fBig : _fMid;
                        string num = (index + 1).ToString();
                        SizeF sz = g.MeasureString(num, f);
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(245, 255, 255, 255)))
                            g.DrawString(num, f, tb, chip.X + (chip.Width - sz.Width) / 2f, chip.Y + (chip.Height - sz.Height) / 2f);
                    }
                    else
                    {
                        Font f = hot ? _fBig : _fMid;
                        string num = (index + 1).ToString();
                        SizeF sz = g.MeasureString(num, f);
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                            g.DrawString(num, f, tb, r.X + (r.Width - sz.Width) / 2f, r.Y + (r.Height - sz.Height) / 2f);
                    }
        }

        private void RenderEdit(Graphics g, Rectangle vs)
        {
            for (int i = 0; i < _zones.Count; i++)
            {
                Rectangle z = _zones[i];
                Rectangle r = new Rectangle(z.X - vs.X, z.Y - vs.Y, z.Width, z.Height);
                int rad = Math.Min(18, Math.Min(r.Width, r.Height) / 4);
                Rectangle grad = new Rectangle(r.X, r.Y, Math.Max(2, r.Width), Math.Max(2, r.Height));
                using (GraphicsPath p = Draw.Round(r, rad))
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(grad,
                            i == _sel ? Color.FromArgb(120, 132, 80, 255) : Color.FromArgb(78, 118, 76, 236),
                            i == _sel ? Color.FromArgb(150, 86, 34, 220) : Color.FromArgb(104, 62, 24, 178), 90f))
                        g.FillPath(b, p);
                    using (Pen sh = new Pen(Color.FromArgb(170, 0, 0, 0), 5f)) g.DrawPath(sh, p);
                    using (Pen pen = new Pen(i == _sel ? Color.White : Color.FromArgb(235, 226, 214, 255), i == _sel ? 3.4f : 2.2f)) g.DrawPath(pen, p);
                }
                Rectangle sheen = new Rectangle(r.X + rad, r.Y + 2, Math.Max(2, r.Width - rad * 2), 10);
                if (sheen.Width > 6 && r.Height > 26)
                {
                    using (GraphicsPath sp = Draw.Round(sheen, 5))
                    using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(sheen.X, sheen.Y, sheen.Width, 12), Color.FromArgb(i == _sel ? 150 : 90, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                        g.FillPath(sb, sp);
                }
                // numero em chip de vidro para ficar legivel sobre qualquer papel de parede
                Rectangle badge = new Rectangle(r.X + 10, r.Y + 10, 44, 34);
                using (GraphicsPath bp = Draw.Round(badge, 11))
                {
                    using (LinearGradientBrush bb = new LinearGradientBrush(new Rectangle(badge.X, badge.Y, badge.Width, badge.Height), Color.FromArgb(216, 16, 12, 26), Color.FromArgb(198, 8, 6, 16), 90f))
                        g.FillPath(bb, bp);
                    using (Pen pen = new Pen(Color.FromArgb(110, 255, 255, 255), 1.2f)) g.DrawPath(pen, bp);
                }
                using (SolidBrush tb = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString((i + 1).ToString(), _fNum, tb, badge, sf);
                }
            }

            if (!_rubber.IsEmpty)
            {
                Rectangle r = new Rectangle(_rubber.X - vs.X, _rubber.Y - vs.Y, _rubber.Width, _rubber.Height);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 120, 200, 255))) g.FillRectangle(b, r);
                using (Pen p = new Pen(Color.White, 2f)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1); }
            }

            if (_sel >= 0 && _sel < _zones.Count)
            {
                Rectangle[] hs = HandleRects(_zones[_sel]);
                for (int i = 0; i < hs.Length; i++)
                {
                    Rectangle hr = new Rectangle(hs[i].X - vs.X, hs[i].Y - vs.Y, hs[i].Width, hs[i].Height);
                    using (GraphicsPath hp = new GraphicsPath())
                    {
                        hp.AddEllipse(hr);
                        Rectangle shr = new Rectangle(hr.X, hr.Y + 2, hr.Width, hr.Height);
                        using (GraphicsPath shp = new GraphicsPath())
                        {
                            shp.AddEllipse(shr);
                            using (SolidBrush sh = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillPath(sh, shp);
                        }
                        using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, hp);
                        using (Pen p = new Pen(Color.FromArgb(235, Brand.AccentLight), 2.4f)) g.DrawPath(p, hp);
                    }
                }
            }

            Rectangle mon = EditBounds.IsEmpty ? new Rectangle(vs.X, vs.Y, vs.Width, vs.Height) : EditBounds;
            int px = mon.Left + 34, py = mon.Top + 30;
            int pw = Math.Min(mon.Width - 620, 1180);
            Rectangle panel = new Rectangle(px - vs.X, py - vs.Y, pw, 156);
            Draw.GlassPanel(g, panel, 18, 54, 22);
            using (GraphicsPath hp2 = Draw.Round(panel, 18))
            using (Pen p = new Pen(Color.FromArgb(180, Brand.Accent), 1.6f)) g.DrawPath(p, hp2);
            using (LinearGradientBrush gb = new LinearGradientBrush(new Rectangle(panel.X + 18, panel.Y + 1, Math.Max(2, panel.Width - 36), 10), Color.FromArgb(90, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            using (GraphicsPath gp = Draw.Round(new Rectangle(panel.X + 18, panel.Y + 1, Math.Max(2, panel.Width - 36), 10), 5))
                g.FillPath(gb, gp);

            using (SolidBrush tb = new SolidBrush(Color.White))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(235, Brand.AccentLight)))
            {
                g.DrawString(Lang.T("cv.hud"), _fMid, sb, panel.X + 22, panel.Y + 14);
                string info = Lang.F("cv.count", _zones.Count);
                if (_sel >= 0 && _sel < _zones.Count)
                {
                    Rectangle zz = _zones[_sel];
                    info += "     #" + (_sel + 1) + "   " + zz.X + "," + zz.Y + "   " + zz.Width + " x " + zz.Height;
                }
                else if (!_rubber.IsEmpty)
                {
                    info += "     " + _rubber.X + "," + _rubber.Y + "   " + _rubber.Width + " x " + _rubber.Height;
                }
                g.DrawString(info, _fHelp, tb, panel.X + 22, panel.Y + 58);
                using (Font ft = new Font("Segoe UI", 11.5f))
                using (StringFormat wrap = new StringFormat(StringFormatFlags.LineLimit))
                    g.DrawString(Lang.T("cv.help"), ft, tb, new RectangleF(panel.X + 22, panel.Y + 92, panel.Width - 44, 58), wrap);
            }

            int bw = 168, bh = 44, gap = 12;
            int right = mon.Right - 34;
            _btnNew = new Rectangle(right - bw, mon.Top + 30, bw, bh);
            _btnClear = new Rectangle(right - bw * 2 - gap, mon.Top + 30, bw, bh);
            _btnUndo = new Rectangle(right - bw * 3 - gap * 2, mon.Top + 30, bw, bh);
            _btnSave = new Rectangle(right - bw * 4 - gap * 3, mon.Top + 30, bw, bh);
            EditButton(g, vs, _btnSave, Lang.T("save"), true);
            EditButton(g, vs, _btnUndo, Lang.T("cv.undo"), false);
            EditButton(g, vs, _btnClear, Lang.T("cv.clear"), false);
            EditButton(g, vs, _btnNew, Lang.T("cv.new"), false);
        }

        private void EditButton(Graphics g, Rectangle vs, Rectangle b, string text, bool accent)
        {
            Rectangle r = new Rectangle(b.X - vs.X, b.Y - vs.Y, b.Width, b.Height);
            using (SolidBrush fill = new SolidBrush(accent ? Color.FromArgb(230, Brand.Accent) : Color.FromArgb(210, 30, 24, 46)))
                g.FillRectangle(fill, r);
            using (Pen p = new Pen(Color.FromArgb(210, 255, 255, 255), 2f)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (SolidBrush tb = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, _fNum, tb, r, sf);
            }
        }

        // superficie propria (DIB): evita o GetHbitmap (copia de 25 MB) a cada quadro
        private IntPtr _memDc = IntPtr.Zero, _dib = IntPtr.Zero, _oldDib = IntPtr.Zero, _bits = IntPtr.Zero;
        private int _dibW, _dibH;

        private void EnsureDib(int w, int h)
        {
            if (_memDc != IntPtr.Zero && _dibW == w && _dibH == h) return;
            ReleaseDib();
            IntPtr screen = GetDC(IntPtr.Zero);
            _memDc = CreateCompatibleDC(screen);
            ReleaseDC(IntPtr.Zero, screen);
            BITMAPINFOHEADER bi = new BITMAPINFOHEADER();
            bi.biSize = 40; bi.biWidth = w; bi.biHeight = -h; bi.biPlanes = 1; bi.biBitCount = 32; bi.biCompression = 0;
            _dib = CreateDIBSection(_memDc, ref bi, 0, out _bits, IntPtr.Zero, 0);
            if (_dib != IntPtr.Zero) _oldDib = SelectObject(_memDc, _dib);
            _dibW = w;
            _dibH = h;
        }

        private void ReleaseDib()
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldDib != IntPtr.Zero) SelectObject(_memDc, _oldDib);
                if (_dib != IntPtr.Zero) DeleteObject(_dib);
                DeleteDC(_memDc);
            }
            _memDc = _dib = _oldDib = _bits = IntPtr.Zero;
            _dibW = _dibH = 0;
        }

        private void Push(Bitmap bmp, Rectangle vs)
        {
            EnsureDib(bmp.Width, bmp.Height);
            if (_memDc == IntPtr.Zero || _bits == IntPtr.Zero)
            {
                IntPtr s0 = GetDC(IntPtr.Zero);
                IntPtr m0 = CreateCompatibleDC(s0);
                IntPtr h0 = bmp.GetHbitmap(Color.FromArgb(0));
                IntPtr o0 = SelectObject(m0, h0);
                POINT ps0 = new POINT();
                POINT pd0 = new POINT(); pd0.X = vs.X; pd0.Y = vs.Y;
                SIZE sz0 = new SIZE(); sz0.cx = bmp.Width; sz0.cy = bmp.Height;
                BLENDFUNC bf0 = new BLENDFUNC(); bf0.op = 0; bf0.flags = 0; bf0.alpha = 255; bf0.format = 1;
                UpdateLayeredWindow(Handle, s0, ref pd0, ref sz0, m0, ref ps0, 0, ref bf0, 2);
                SelectObject(m0, o0);
                DeleteObject(h0);
                DeleteDC(m0);
                ReleaseDC(IntPtr.Zero, s0);
                return;
            }
            System.Drawing.Imaging.BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            try
            {
                int row = bmp.Width * 4;
                if (bd.Stride == row) CopyMemory(_bits, bd.Scan0, (IntPtr)((long)row * bmp.Height));
                else
                {
                    for (int y = 0; y < bmp.Height; y++)
                        CopyMemory((IntPtr)((long)_bits + (long)y * row), (IntPtr)((long)bd.Scan0 + (long)y * bd.Stride), (IntPtr)row);
                }
            }
            finally { bmp.UnlockBits(bd); }
            IntPtr screen = GetDC(IntPtr.Zero);
            POINT src = new POINT();
            POINT dst = new POINT(); dst.X = vs.X; dst.Y = vs.Y;
            SIZE size = new SIZE(); size.cx = bmp.Width; size.cy = bmp.Height;
            BLENDFUNC bf = new BLENDFUNC(); bf.op = 0; bf.flags = 0; bf.alpha = 255; bf.format = 1;
            UpdateLayeredWindow(Handle, screen, ref dst, ref size, _memDc, ref src, 0, ref bf, 2);
            ReleaseDC(IntPtr.Zero, screen);        }
    }
    internal class ConfigForm : Form
    {
        private const int DW = 1000;
        private const int DH = 1070;

        private readonly List<Mon> _mons;
        private readonly Config _cfg;
        private readonly Func<Mon, bool> _editZones;
        private readonly Action _checkUpdates;
        private Action _reopen;
        private readonly SNCombo _cmbLang;
        private readonly SNCombo _cmbMon;
        private readonly SNCombo _cmbType;
        private readonly SNNum _numN;
        private readonly SNNum _numGap;
        private readonly SNNum _numMargin;
        private readonly SNCheck _chkMemory;
        private readonly SNCheck _chkDrag;
        private List<Rectangle> _canvas = new List<Rectangle>();
        private readonly Panel _preview;
        private readonly List<Mon> _items = new List<Mon>();
        private string _status = "";
        private float _sc = 1f;
        private int W = DW;
        private int H = DH;
        private Bitmap _static;

        private static readonly string[] Types = { "prioritygrid", "grid", "cols", "rows", "focus", "mainleft", "mainright", "canvas" };

        public static Rectangle CenteredRect()
        {
            Screen s = Screen.FromPoint(Cursor.Position);
            Rectangle wa = s.WorkingArea;
            // janela compacta: no maximo 720x770, como era antes
            float sc = Math.Min(0.72f, Math.Min((wa.Width - 40f) / DW, (wa.Height - 30f) / DH));
            int w = (int)Math.Round(DW * sc), h = (int)Math.Round(DH * sc);
            return new Rectangle(wa.X + (wa.Width - w) / 2, wa.Y + (wa.Height - h) / 2, w, h);
        }

        public void SetFrost(Bitmap shot)
        {
            BuildStatic();
            if (_preview != null) _preview.Invalidate();
        }

        private Rectangle R(int x, int y, int w, int h)
        {
            return new Rectangle((int)Math.Round(x * _sc), (int)Math.Round(y * _sc), (int)Math.Round(w * _sc), (int)Math.Round(h * _sc));
        }

        private int S(int v) { return (int)Math.Round(v * _sc); }

        private Font F(float size, FontStyle st) { return new Font("Segoe UI", Math.Max(6f, size * _sc), st); }

        public ConfigForm(List<Mon> mons, Config cfg, Func<Mon, bool> editZones, Action checkUpdates, Action reopen)
        {
            _reopen = reopen;
            _mons = mons;
            _cfg = cfg;
            _editZones = editZones;
            _checkUpdates = checkUpdates;

            Rectangle r0 = CenteredRect();
            W = r0.Width;
            H = r0.Height;
            _sc = W / (float)DW;

            Text = Brand.Name;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(W, H);
            Bounds = r0;
            BackColor = Brand.Bg;
            ForeColor = Brand.Text;
            Font = new Font("Segoe UI", Math.Max(8f, 12f * _sc));
            DoubleBuffered = true;
            KeyPreview = true;
            ShowInTaskbar = true;
            Icon = Brand.AppIcon();
            try { Region = new Region(Draw.Round(new Rectangle(0, 0, W, H), S(28))); } catch { }

            SNButton close = new SNButton();
            close.Ghost = true;
            close.Icon = Draw.Ico.Close;
            close.Bounds = R(916, 46, 53, 60);
            close.Click += new EventHandler(delegate(object s, EventArgs e) { Close(); });

            _cmbMon = new SNCombo();
            _cmbMon.Font = F(14f, FontStyle.Regular);
            _cmbMon.Bounds = R(157, 201, 412, 53);
            foreach (Mon m in mons)
            {
                _items.Add(m);
                _cmbMon.Items.Add(Lang.F("m.monitor", _items.Count) + "   \u00b7   " + m.Bounds.Width + " x " + m.Bounds.Height + (m.Primary ? "  \u2605" : ""));
            }
            if (_cmbMon.Items.Count > 0) _cmbMon.SelectedIndex = 0;

            _cmbType = new SNCombo();
            _cmbType.Font = F(15.5f, FontStyle.Regular);
            _cmbType.Bounds = R(684, 201, 264, 53);
            foreach (string s in Lang.TypeNames()) _cmbType.Items.Add(s);

            _numN = new SNNum();
            _numN.Font = F(15.5f, FontStyle.Regular);
            _numN.Bounds = R(138, 265, 152, 53);
            _numN.Minimum = 1; _numN.Maximum = 16; _numN.Value = 3;

            _numGap = new SNNum();
            _numGap.Font = F(15.5f, FontStyle.Regular);
            _numGap.Bounds = R(404, 265, 132, 53);
            _numGap.Minimum = 0; _numGap.Maximum = 80; _numGap.Value = 16;

            _numMargin = new SNNum();
            _numMargin.Font = F(15.5f, FontStyle.Regular);
            _numMargin.Bounds = R(625, 265, 134, 53);
            _numMargin.Minimum = 0; _numMargin.Maximum = 80; _numMargin.Value = 0;

            _preview = new Panel();
            _preview.Bounds = R(40, 418, 924, 233);
            _preview.BackColor = Color.FromArgb(15, 12, 23);
            _preview.Paint += new PaintEventHandler(Preview_Paint);
            _preview.Resize += new EventHandler(delegate(object s, EventArgs e)
            {
                try { _preview.Region = new Region(Draw.Round(new Rectangle(0, 0, _preview.Width, _preview.Height), S(22))); }
                catch { }
            });

            _cmbLang = new SNCombo();
            _cmbLang.Font = F(15.5f, FontStyle.Regular);
            _cmbLang.Bounds = R(633, 46, 249, 60);
            foreach (string n in Lang.Names) _cmbLang.Items.Add(n);
            _cmbLang.SelectedIndex = Math.Max(0, Array.IndexOf(Lang.Codes, Lang.Current));
            _cmbLang.SelectedIndexChanged += new EventHandler(delegate(object s, EventArgs e)
            {
                if (_cmbLang.SelectedIndex < 0) return;
                _cfg.Language = Lang.Codes[_cmbLang.SelectedIndex];
                Lang.Set(_cfg.Language);
                _cfg.Save();
                Close();
                if (_reopen != null) _reopen();
            });

            _chkMemory = new SNCheck();
            _chkMemory.Bounds = R(54, 762, 60, 32);
            _chkMemory.Checked = cfg.RememberPositions;
            _chkMemory.CheckedChanged += new EventHandler(delegate(object s, EventArgs e)
            {
                _cfg.RememberPositions = _chkMemory.Checked;
                _cfg.Save();
                _status = Lang.T(_chkMemory.Checked ? "s.rememberon" : "s.rememberoff");
                BuildStatic();
            });

            _chkDrag = new SNCheck();
            _chkDrag.Bounds = R(54, 806, 60, 32);
            _chkDrag.Checked = cfg.SnapOnDrag;
            _chkDrag.CheckedChanged += new EventHandler(delegate(object s, EventArgs e)
            {
                _cfg.SnapOnDrag = _chkDrag.Checked;
                _cfg.Save();
                _status = Lang.T(_chkDrag.Checked ? "s.dragsnapon" : "s.dragsnapoff");
                BuildStatic();
            });

            SNButton update = new SNButton();
            update.Text = Lang.T("checkupd");
            update.Ghost = true;
            update.Icon = Draw.Ico.Refresh;
            update.Font = F(15f, FontStyle.Regular);
            update.Bounds = R(473, 750, 252, 66);
            update.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                _status = Lang.T("s.checking");
                BuildStatic();
                if (_checkUpdates != null) _checkUpdates();
            });

            SNButton forget = new SNButton();
            forget.Text = Lang.T("forget");
            forget.Ghost = true;
            forget.Icon = Draw.Ico.Trash;
            forget.Font = F(15f, FontStyle.Regular);
            forget.Bounds = R(740, 750, 217, 66);
            forget.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                _cfg.ForgetAllPositions();
                _status = Lang.T("s.forgot");
                BuildStatic();
            });

            SNButton edit = new SNButton();
            edit.Text = Lang.T("editzones");
            edit.Ghost = true;
            edit.Icon = Draw.Ico.Pencil;
            edit.Font = F(15f, FontStyle.Regular);
            edit.Bounds = R(36, 944, 234, 60);
            edit.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                Mon m = SelectedMon();
                if (m == null || _editZones == null) return;
                if (!_editZones(m)) return;
                LoadSelected();
                _status = Lang.F("s.saved", m.Device);
                _preview.Invalidate();
                BuildStatic();
            });

            SNButton save = new SNButton();
            save.Text = Lang.T("save");
            save.Accent = true;
            save.Icon = Draw.Ico.Save;
            save.Font = F(15f, FontStyle.Regular);
            save.Bounds = R(587, 944, 194, 60);
            save.Click += new EventHandler(Save_Click);

            SNButton donate = new SNButton();
            donate.Text = Lang.T("menu.apoie");
            donate.Ghost = true;
            donate.Font = F(15f, FontStyle.Regular);
            donate.Bounds = R(286, 944, 282, 60);
            donate.Click += new EventHandler(delegate(object s, EventArgs e) { new DonateForm().Show(); });

            SNButton closeBtn = new SNButton();
            closeBtn.Text = Lang.T("close");
            closeBtn.Ghost = true;
            closeBtn.Icon = Draw.Ico.Close;
            closeBtn.Font = F(15f, FontStyle.Regular);
            closeBtn.Bounds = R(793, 944, 184, 60);
            closeBtn.Click += new EventHandler(delegate(object s, EventArgs e) { Close(); });

            Controls.Add(close);
            Controls.Add(_cmbMon);
            Controls.Add(_cmbLang);
            Controls.Add(_cmbType);
            Controls.Add(_numN);
            Controls.Add(_numGap);
            Controls.Add(_numMargin);
            Controls.Add(_preview);
            Controls.Add(_chkMemory);
            Controls.Add(_chkDrag);
            Controls.Add(update);
            Controls.Add(forget);
            Controls.Add(edit);
            Controls.Add(donate);
            Controls.Add(save);
            Controls.Add(closeBtn);

            _cmbMon.SelectedIndexChanged += new EventHandler(delegate(object s, EventArgs e) { LoadSelected(); });
            _cmbType.SelectedIndexChanged += new EventHandler(delegate(object s, EventArgs e) { _preview.Invalidate(); });
            _numN.ValueChanged += new EventHandler(delegate(object s, EventArgs e) { _preview.Invalidate(); });
            _numGap.ValueChanged += new EventHandler(delegate(object s, EventArgs e) { _preview.Invalidate(); });
            _numMargin.ValueChanged += new EventHandler(delegate(object s, EventArgs e) { _preview.Invalidate(); });

            KeyDown += new KeyEventHandler(delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) Close();
                if (e.KeyCode == Keys.Enter) { Save_Click(null, EventArgs.Empty); }
            });

            LoadSelected();
            BuildStatic();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1)
                {
                    Point p = PointToClient(new Point(Cursor.Position.X, Cursor.Position.Y));
                    if (p.Y < S(150)) m.Result = (IntPtr)2;
                }
                return;
            }
            base.WndProc(ref m);
        }

        private Mon SelectedMon()
        {
            int i = _cmbMon.SelectedIndex;
            if (i < 0 || i >= _items.Count) return null;
            return _items[i];
        }

        private ZoneSet Current()
        {
            ZoneSet z = new ZoneSet();
            int i = _cmbType.SelectedIndex;
            z.Type = (i >= 0 && i < Types.Length) ? Types[i] : "prioritygrid";
            z.N = _numN.Value;
            z.Gap = _numGap.Value;
            z.Margin = _numMargin.Value;
            // o layout Custom guarda as zonas desenhadas: nunca sobrescrever com lista vazia
            if (z.Type == "canvas")
            {
                z.Canvas.AddRange(_canvas);
                if (z.Canvas.Count > 0) z.N = z.Canvas.Count;
            }
            return z;
        }

        private void LoadSelected()
        {
            Mon m = SelectedMon();
            if (m == null) return;
            ZoneSet z = _cfg.For(m.Device);
            int idx = Array.IndexOf(Types, z.Type);
            if (idx < 0) idx = 0;
            if (_cmbType.SelectedIndex != idx) _cmbType.SelectedIndex = idx;
            _numN.Value = z.N;
            _numGap.Value = z.Gap;
            _numMargin.Value = z.Margin;
            _canvas = new List<Rectangle>(z.Canvas);
            _preview.Invalidate();
        }

        private void Preview_Paint(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int pw = _preview.Width, ph = _preview.Height;
            if (pw < 8 || ph < 8) return;
            float dw = pw / _sc, dh = ph / _sc;
            using (SolidBrush bg = new SolidBrush(Brand.Bg)) g.FillRectangle(bg, 0, 0, pw, ph);
            if (_static != null) g.DrawImage(_static, new Rectangle(-_preview.Left, -_preview.Top, W, H));
            using (GraphicsPath p = Draw.Round(new Rectangle(0, 0, pw - 1, ph - 1), S(22)))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, pw, ph + 1), Color.FromArgb(42, 255, 255, 255), Color.FromArgb(14, 255, 255, 255), 90f)) g.FillPath(b, p);
                using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(0, 0, pw, ph + 1), Color.FromArgb(120, 255, 255, 255), Color.FromArgb(30, 255, 255, 255), 90f))
                using (Pen pen = new Pen(lb, 1.3f)) g.DrawPath(pen, p);
            }
            if (Math.Abs(_sc - 1f) > 0.002f) g.ScaleTransform(_sc, _sc);
            Mon m = SelectedMon();
            if (m == null) return;
            ZoneSet z = Current();
            float padX = 26f, padY = 18f;
            Rectangle avail = new Rectangle((int)padX, (int)padY, (int)(dw - padX * 2), (int)(dh - padY * 2));
            if (avail.Width < 20 || avail.Height < 12) return;
            float sc2 = Math.Min(avail.Width / (float)m.Bounds.Width, avail.Height / (float)m.Bounds.Height);
            int sw = Math.Max(8, (int)(m.Bounds.Width * sc2)), sh = Math.Max(6, (int)(m.Bounds.Height * sc2));
            Rectangle screen = new Rectangle(avail.X + (avail.Width - sw) / 2, avail.Y + (avail.Height - sh) / 2, sw, sh);
            Rectangle plate = new Rectangle(screen.X - 12, screen.Y - 12, screen.Width + 24, screen.Height + 24);
            using (GraphicsPath fp = Draw.Round(plate, 18))
            {
                using (LinearGradientBrush fb = new LinearGradientBrush(new Rectangle(plate.X, plate.Y, plate.Width, Math.Max(2, plate.Height)), Color.FromArgb(110, 20, 16, 48), Color.FromArgb(64, 12, 9, 30), 90f))
                    g.FillPath(fb, fp);
                using (LinearGradientBrush lb2 = new LinearGradientBrush(new Rectangle(plate.X, plate.Y, plate.Width, Math.Max(2, plate.Height)), Color.FromArgb(80, 255, 255, 255), Color.FromArgb(24, 255, 255, 255), 90f))
                using (Pen pen = new Pen(lb2, 1.1f)) g.DrawPath(pen, fp);
            }
            using (GraphicsPath sp = Draw.Round(screen, 12))
            {
                using (LinearGradientBrush sb = new LinearGradientBrush(new Rectangle(screen.X, screen.Y, screen.Width, Math.Max(2, screen.Height)), Color.FromArgb(200, 26, 20, 62), Color.FromArgb(220, 14, 11, 36), 90f))
                    g.FillPath(sb, sp);
            }
            List<Rectangle> zs = z.Compute(m.Bounds);
            using (Font f2 = new Font("Segoe UI Semibold", 15f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleCenter))
            {
                for (int i = 0; i < zs.Count; i++)
                {
                    Rectangle r = zs[i];
                    Rectangle rr = new Rectangle(screen.X + (int)(r.X * sc2), screen.Y + (int)(r.Y * sc2), Math.Max(3, (int)(r.Width * sc2)), Math.Max(3, (int)(r.Height * sc2)));
                    rr.Inflate(-9, -9);
                    if (rr.Width < 8 || rr.Height < 8) continue;
                    using (GraphicsPath p = Draw.Round(rr, 16))
                    {
                        using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(rr.X, rr.Y, rr.Width, Math.Max(2, rr.Height)), Color.FromArgb(198, 150, 126, 255), Color.FromArgb(182, 96, 62, 226), 62f))
                            g.FillPath(b, p);
                        using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(rr.X, rr.Y, rr.Width, Math.Max(2, rr.Height)), Color.FromArgb(240, 232, 236, 255), Color.FromArgb(96, 150, 205, 255), 90f))
                        using (Pen pen = new Pen(lb, 1.8f)) g.DrawPath(pen, p);
                    }
                    if (rr.Height > 30)
                    {
                        Rectangle sheen = new Rectangle(rr.X + 6, rr.Y + 2, Math.Max(2, rr.Width - 12), 5);
                        using (GraphicsPath sp2 = Draw.Round(sheen, 3))
                        using (LinearGradientBrush sb2 = new LinearGradientBrush(new Rectangle(sheen.X, sheen.Y, sheen.Width, 10), Color.FromArgb(96, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                            g.FillPath(sb2, sp2);
                    }
                    int d = 36;
                    Rectangle chip = new Rectangle(rr.X + 14, rr.Y + 14, d, d);
                    if (chip.Right > rr.Right - 6 || chip.Bottom > rr.Bottom - 6) chip = new Rectangle(rr.X + 6, rr.Y + 6, Math.Max(20, d - 10), Math.Max(20, d - 10));
                    using (GraphicsPath cp = new GraphicsPath())
                    {
                        cp.AddEllipse(chip);
                        using (SolidBrush cb = new SolidBrush(Color.FromArgb(96, 255, 255, 255))) g.FillPath(cb, cp);
                        using (Pen pen = new Pen(Color.FromArgb(210, 255, 255, 255), 1.5f)) g.DrawPath(pen, cp);
                    }
                    Draw.Text(g, (i + 1).ToString(), f2, Color.White, chip, sf);
                }
            }
        }

        private void Save_Click(object s, EventArgs e)
        {
            Mon m = SelectedMon();
            if (m == null) return;
            ZoneSet nz = Current();
            // Custom sem zonas desenhadas: parte do layout que ja estava no monitor
            if (nz.Type == "canvas" && nz.Canvas.Count == 0)
            {
                ZoneSet old = _cfg.For(m.Device);
                if (old.Type != "canvas" || old.Canvas.Count == 0)
                {
                    List<Rectangle> seed = old.Compute(m.Bounds);
                    foreach (Rectangle zz in seed) nz.Canvas.Add(Layouts.Normalize(m.Bounds, zz));
                    if (nz.Canvas.Count > 0) nz.N = nz.Canvas.Count;
                }
            }
            _cfg.Set(m.Device, nz);
            _status = Lang.F("s.saved", m.Device);
            _preview.Invalidate();
            BuildStatic();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_static == null) BuildStatic();
            if (_static != null) e.Graphics.DrawImageUnscaled(_static, 0, 0);
        }

        /// <summary>Camada estatica (fundo, cartoes, textos) desenhada uma vez por tamanho.</summary>
        private void BuildStatic()
        {
            if (_static != null) _static.Dispose();
            _static = new Bitmap(W, H);
            using (Graphics g = Graphics.FromImage(_static))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Bitmap bd = Draw.Backdrop(W, H);
                if (bd != null) g.DrawImageUnscaled(bd, 0, 0);
                else using (SolidBrush b = new SolidBrush(Brand.Bg)) g.FillRectangle(b, 0, 0, W, H);
                if (Math.Abs(_sc - 1f) > 0.002f) g.ScaleTransform(_sc, _sc);
            Draw.GlassCard(g, new Rectangle(18, 16, 964, 126), 28, 56);

            Image logo = Brand.Logo();
            Rectangle lr = new Rectangle(36, 32, 92, 92);
            if (logo != null)
            {
                GraphicsState st = g.Save();
                using (GraphicsPath p = Draw.Round(lr, 24))
                {
                    g.SetClip(p, CombineMode.Intersect);
                    g.DrawImage(logo, lr);
                }
                g.Restore(st);
            }
            using (GraphicsPath lp = Draw.Round(lr, 24))
            using (Pen pen = new Pen(Color.FromArgb(180, 255, 255, 255), 1.5f)) g.DrawPath(pen, lp);

            using (Font ft = new Font("Segoe UI Semibold", 32f))
            {
                float ws = g.MeasureString("Snoop ", ft).Width - 6;
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, "Snoop ", ft, Color.White, new Rectangle(156, 40, (int)ws + 10, 46), sf);
                Rectangle gr = new Rectangle(146 + (int)ws, 40, (int)g.MeasureString("WinZones", ft).Width + 12, 46);
                using (LinearGradientBrush gb = new LinearGradientBrush(gr, Color.FromArgb(172, 106, 255), Color.FromArgb(112, 194, 255), 0f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    g.DrawString("WinZones", ft, gb, gr, sf);
            }
            using (Font fs = new Font("Segoe UI", 12.5f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, "Snoop App's  \u00b7  " + Lang.T("title") + "  \u00b7  v" + Brand.Version, fs, Color.FromArgb(222, 222, 214, 242), new Rectangle(158, 88, 520, 24), sf);

            using (Font fs = new Font("Segoe UI", 15f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleRight))
                Draw.Text(g, Lang.T("language"), fs, Color.FromArgb(232, 232, 226, 248), new Rectangle(400, 58, 190, 34), sf);

            Card(g, new Rectangle(18, 157, 964, 192), Lang.T("c.layout"), Draw.Ico.Monitor);
            Card(g, new Rectangle(18, 369, 964, 313), Lang.T("c.preview"), Draw.Ico.None);
            Card(g, new Rectangle(18, 705, 964, 201), Lang.T("c.options"), Draw.Ico.None);

            Lbl(g, Lang.T("monitor"), 43, 212, 106, 32);
            Lbl(g, Lang.T("layout"), 600, 212, 76, 32);
            Lbl(g, Lang.T("zones"), 43, 277, 88, 32);
            Lbl(g, Lang.T("gap"), 320, 277, 82, 32);
            Lbl(g, Lang.T("border"), 552, 277, 70, 32);
            Lbl(g, Lang.T("remember"), 128, 762, 340, 32, 15f);
            Lbl(g, Lang.T("c.dragsnap"), 128, 806, 340, 32, 15f);

            using (Font fs = new Font("Segoe UI", 12.5f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
            {
                Draw.Text(g, Lang.F("m.remembered", _cfg.Positions.Count), fs, Color.FromArgb(206, 222, 216, 242), new Rectangle(43, 846, 420, 24), sf);
                if (_status.Length > 0)
                    Draw.Text(g, _status, fs, Color.FromArgb(240, 188, 158, 255), new Rectangle(470, 846, 480, 24), sf);
            }
        
            }
            AssignBacking(Controls, _static);
            if (_preview != null) _preview.Invalidate();
            Invalidate();
        }

        private static void AssignBacking(Control.ControlCollection cs, Image img)
        {
            foreach (Control c in cs)
            {
                SNButton b = c as SNButton;
                if (b != null) { b.Backing = img; b.Invalidate(); continue; }
                SNCombo cb = c as SNCombo;
                if (cb != null) { cb.Backing = img; cb.Invalidate(); continue; }
                SNNum nu = c as SNNum;
                if (nu != null) { nu.Backing = img; nu.Invalidate(); continue; }
                SNCheck ck = c as SNCheck;
                if (ck != null) { ck.Backing = img; ck.Invalidate(); continue; }
            }
        }

        private void Lbl(Graphics g, string text, int x, int y, int w, int h)
        {
            Lbl(g, text, x, y, w, h, 15f);
        }

        private void Lbl(Graphics g, string text, int x, int y, int w, int h, float size)
        {
            using (Font f = new Font("Segoe UI", size))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, text, f, Color.FromArgb(236, 240, 234, 252), new Rectangle(x, y, w, h), sf);
        }

        private void Card(Graphics g, Rectangle r, string title, Draw.Ico icon)
        {
            Draw.GlassCard(g, r, 26, 34);
            Draw.FillRound(g, new Rectangle(r.X + 25, r.Y + 19, 6, 22), 3, Color.FromArgb(230, 186, 140, 255));
            int tx = r.X + 50;
            if (icon != Draw.Ico.None)
            {
                Draw.IconDraw(g, icon, new Rectangle(r.X + 48, r.Y + 18, 23, 23), Color.FromArgb(226, 232, 224, 252), 1.7f);
                tx = r.X + 80;
            }
            using (Font ft = new Font("Segoe UI Semibold", 13f))
                Draw.TextSpaced(g, title.ToUpperInvariant(), ft, Color.FromArgb(238, 242, 234, 254), new Rectangle(tx, r.Y + 15, 600, 30), 1.3f);
        }
    }

    internal static class Updater
    {
        public static volatile bool Done;
        public static volatile bool Manual;
        public static string Latest;
        public static string Notes = "";
        public static string Url;
        public static string Sha;
        public static volatile int Progress;
        public static volatile bool Downloading;
        public static volatile bool Downloaded;
        public static volatile bool DownloadFailed;
        public static string DownloadPath;
        private static bool _checked;
        private static bool _busy;

        public static void Recheck(bool manual)
        {
            if (_busy) return;
            _busy = true;
            _checked = false;
            Done = false;
            Manual = manual;
            Latest = null;
            Notes = "";
            Url = null;
            Sha = null;
            Thread t = new Thread(new ThreadStart(DoCheck));
            t.IsBackground = true;
            t.Start();
        }

        public static void BeginCheck()
        {
            if (_checked) return;
            _checked = true;
            Recheck(false);
        }

        private static void DoCheck()
        {
            try
            {
                string json;
                using (WebClient wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "SnoopWinZones/" + Brand.Version;
                    wc.Headers[HttpRequestHeader.CacheControl] = "no-cache";
                    // o JSON vem em UTF-8 sem charset no cabecalho: sem isso os acentos viram "Ã§"
                    wc.Encoding = Encoding.UTF8;
                    json = wc.DownloadString(Brand.UpdatesUrl + "?t=" + DateTime.Now.Ticks);
                }
                int app = json.IndexOf("\"winzones\"");
                if (app >= 0)
                {
                    int win = json.IndexOf("\"windows\"", app);
                    if (win > 0)
                    {
                        string v = Field(json, win, "version");
                        string u = Field(json, win, "url");
                        string s = Field(json, win, "sha256");
                        string n = Field(json, win, "notes");
                        if (v != null && u != null && IsNewer(v, Brand.Version))
                        {
                            Latest = v;
                            Url = u;
                            Sha = s;
                            Notes = n == null ? "" : n;
                            Program.Log("update found " + v);
                        }
                    }
                }
            }
            catch (Exception ex) { Program.Log("update check err " + ex.Message); }
            _busy = false;
            Done = true;
        }

        private static string Field(string json, int start, string name)
        {
            string key = "\"" + name + "\":\"";
            int i = json.IndexOf(key, start);
            if (i < 0) return null;
            i += key.Length;
            int j = json.IndexOf('"', i);
            if (j < 0) return null;
            return json.Substring(i, j - i);
        }

        public static bool IsNewer(string remote, string current)
        {
            int[] a = Parts(remote);
            int[] b = Parts(current);
            for (int i = 0; i < 3; i++)
            {
                if (a[i] > b[i]) return true;
                if (a[i] < b[i]) return false;
            }
            return false;
        }

        private static int[] Parts(string v)
        {
            int[] r = new int[3];
            if (v == null) return r;
            string[] p = v.Split('.');
            for (int i = 0; i < 3 && i < p.Length; i++) int.TryParse(p[i], out r[i]);
            return r;
        }

        public static void BeginDownload()
        {
            if (Downloading || Downloaded || Url == null) return;
            Downloading = true;
            DownloadFailed = false;
            Progress = 0;
            Thread t = new Thread(new ThreadStart(DoDownload));
            t.IsBackground = true;
            t.Start();
        }

        private static void DoDownload()
        {
            try
            {
                string dir = Path.Combine(Program.DataDir, "update");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "SnoopWinZones.new.exe");
                if (File.Exists(file)) File.Delete(file);
                using (WebClient wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "SnoopWinZones/" + Brand.Version;
                    wc.DownloadProgressChanged += new DownloadProgressChangedEventHandler(delegate(object s, DownloadProgressChangedEventArgs e) { Progress = e.ProgressPercentage; });
                    wc.DownloadFile(Url, file);
                }
                if (Sha != null && Sha.Length == 64 && !string.Equals(Hash(file), Sha, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("sha256 nao confere");
                DownloadPath = file;
                Progress = 100;
                Downloaded = true;
                Program.Log("update downloaded " + file);
            }
            catch (Exception ex)
            {
                Program.Log("update download err " + ex.Message);
                DownloadFailed = true;
            }
            Downloading = false;
        }

        public static string Hash(string path)
        {
            using (FileStream fs = File.OpenRead(path))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static void Apply()
        {
            if (DownloadPath == null || !File.Exists(DownloadPath)) return;
            string exe = Application.ExecutablePath;
            string cmd = Path.Combine(Path.GetTempPath(), "snoopwinzones-update.cmd");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            sb.AppendLine(":wait");
            sb.AppendLine("tasklist /fi \"imagename eq SnoopWinZones.exe\" | find /i \"SnoopWinZones.exe\" >nul");
            sb.AppendLine("if not errorlevel 1 (");
            sb.AppendLine("  ping -n 2 127.0.0.1 >nul");
            sb.AppendLine("  goto wait");
            sb.AppendLine(")");
            sb.AppendLine("copy /y \"" + DownloadPath + "\" \"" + exe + "\" >nul");
            sb.AppendLine("start \"\" \"" + exe + "\"");
            sb.AppendLine("del \"%~f0\"");
            File.WriteAllText(cmd, sb.ToString(), Encoding.Default);
            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + cmd + "\"");
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.CreateNoWindow = true;
            Process.Start(psi);
            Program.Log("update apply -> " + exe);
            Application.Exit();
        }
    }

    internal class UpdateForm : Form
    {
        private readonly System.Windows.Forms.Timer _tick;
        private readonly SNButton _btnGo;
        private readonly SNButton _btnLater;
        private string _msg = "";
        private bool _started;
        private Bitmap _static;

        public UpdateForm()
        {
            Text = Lang.T("upd.title") + " - " + Brand.Name;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(580, 342);
            BackColor = Brand.Bg;
            ForeColor = Brand.Text;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            TopMost = true;
            ShowInTaskbar = false;
            try { Region = new Region(Draw.Round(new Rectangle(0, 0, 580, 342), 26)); } catch { }

            _btnLater = new SNButton();
            _btnLater.Text = Lang.T("upd.later");
            _btnLater.Ghost = true;
            _btnLater.Font = new Font("Segoe UI", 11.5f);
            _btnLater.Bounds = new Rectangle(36, 262, 150, 52);
            _btnLater.Click += new EventHandler(delegate(object s, EventArgs e) { Close(); });

            _btnGo = new SNButton();
            _btnGo.Text = Lang.T("upd.now");
            _btnGo.Accent = true;
            _btnGo.Icon = Draw.Ico.Refresh;
            _btnGo.Font = new Font("Segoe UI", 11.5f);
            _btnGo.Bounds = new Rectangle(374, 262, 170, 52);
            _btnGo.Click += new EventHandler(delegate(object s, EventArgs e) { StartDownload(); });

            Controls.Add(_btnLater);
            Controls.Add(_btnGo);

            _tick = new System.Windows.Forms.Timer();
            _tick.Interval = 250;
            _tick.Tick += new EventHandler(delegate(object s, EventArgs e) { Tick(); });
            _tick.Start();
            BuildStatic();
        }

        private void StartDownload()
        {
            _started = true;
            _btnGo.Enabled = false;
            _btnLater.Enabled = false;
            _msg = Lang.F("upd.downloading", Updater.Latest);
            Updater.BeginDownload();
            Invalidate();
        }

        private void Tick()
        {
            if (_started)
            {
                if (Updater.Downloaded) { _tick.Stop(); Updater.Apply(); return; }
                if (Updater.DownloadFailed)
                {
                    _started = false;
                    _msg = Lang.T("upd.failed");
                    _btnGo.Enabled = true;
                    _btnLater.Enabled = true;
                    _btnGo.Text = Lang.T("upd.again");
                }
                Invalidate();
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1) m.Result = (IntPtr)2;
                return;
            }
            base.WndProc(ref m);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font fs = new Font("Segoe UI", 11f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Near;
                sf.Trimming = StringTrimming.EllipsisWord;
                string notes = Updater.Notes;
                if (notes == null || notes.Length == 0) notes = Lang.T("upd.notes");
                if (notes.Length > 250) notes = notes.Substring(0, 250) + "...";
                Draw.Text(g, notes, fs, Color.FromArgb(226, 226, 218, 244), new Rectangle(38, 128, Width - 76, 84), sf);
            }

            if (_started)
            {
                Rectangle bar = new Rectangle(38, 236, Width - 76, 8);
                Draw.FillRound(g, bar, 4, Color.FromArgb(52, 255, 255, 255));
                int w = (Width - 76) * Math.Max(0, Math.Min(100, Updater.Progress)) / 100;
                if (w > 2) Draw.FillRound(g, new Rectangle(bar.X, bar.Y, w, bar.Height), 4, Color.FromArgb(255, 172, 108, 255));
                using (Font fs = new Font("Segoe UI", 10f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, Updater.Progress + "%", fs, Color.FromArgb(220, 226, 218, 244), new Rectangle(38, 206, 240, 22), sf);
            }
            else if (_msg.Length > 0)
            {
                using (Font fs = new Font("Segoe UI", 10f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, _msg, fs, Color.FromArgb(240, 255, 140, 160), new Rectangle(38, 208, Width - 76, 24), sf);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_static == null) BuildStatic();
            if (_static != null) e.Graphics.DrawImageUnscaled(_static, 0, 0);
        }

        /// <summary>Camada estatica (fundo, cartao, logo, titulo) desenhada uma vez.</summary>
        private void BuildStatic()
        {
            if (_static != null) _static.Dispose();
            _static = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(_static))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Bitmap bd = Draw.Backdrop(Width, Height);
                if (bd != null) g.DrawImageUnscaled(bd, 0, 0);
                else using (SolidBrush b = new SolidBrush(Brand.Bg)) g.FillRectangle(b, 0, 0, Width, Height);
                Draw.GlassCard(g, new Rectangle(14, 14, Width - 28, Height - 28), 24, 54);

                Image logo = Brand.Logo();
                Rectangle lr = new Rectangle(38, 36, 68, 68);
                if (logo != null)
                {
                    GraphicsState st = g.Save();
                    using (GraphicsPath gp = Draw.Round(lr, 19)) { g.SetClip(gp, CombineMode.Intersect); g.DrawImage(logo, lr); }
                    g.Restore(st);
                }
                using (GraphicsPath lp = Draw.Round(lr, 19))
                using (Pen pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1.3f)) g.DrawPath(pen, lp);

                using (Font ft = new Font("Segoe UI Semibold", 17f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, Lang.T("upd.title"), ft, Color.White, new Rectangle(122, 40, 400, 30), sf);
                using (Font fv = new Font("Segoe UI", 11.5f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, Lang.F("upd.version", Brand.Version, Updater.Latest), fv, Color.FromArgb(240, 186, 152, 255), new Rectangle(123, 72, 400, 22), sf);
            }
            if (_btnLater != null) { _btnLater.Backing = _static; _btnLater.Invalidate(); }
            if (_btnGo != null) { _btnGo.Backing = _static; _btnGo.Invalidate(); }
            Invalidate();
        }
    }

    /// <summary>Cartao "Apoie o projeto": QR Code Pix, botao de copiar o pix e Discord.</summary>
    internal class DonateForm : Form
    {
        private const int CW = 640;
        private const int CH = 452;

        private readonly SNButton _btnNow;
        private readonly SNButton _btnCopy;
        private readonly SNButton _btnDiscord;
        private readonly SNButton _btnClose;
        private string _status = "";
        private Bitmap _static;

        public DonateForm()
        {
            Text = Lang.T("menu.apoie") + " - " + Brand.Name;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(CW, CH);
            BackColor = Brand.Bg;
            ForeColor = Brand.Text;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            KeyPreview = true;
            TopMost = true;
            ShowInTaskbar = false;
            try { Region = new Region(Draw.Round(new Rectangle(0, 0, CW, CH), 26)); } catch { }

            _btnClose = new SNButton();
            _btnClose.Ghost = true;
            _btnClose.Icon = Draw.Ico.Close;
            _btnClose.Bounds = new Rectangle(CW - 76, 26, 48, 48);
            _btnClose.Click += new EventHandler(delegate(object s, EventArgs e) { Close(); });

            _btnNow = new SNButton();
            _btnNow.Text = Lang.T("donate.now");
            _btnNow.Accent = true;
            _btnNow.Font = new Font("Segoe UI Semibold", 12f);
            _btnNow.Bounds = new Rectangle(224, 134, 376, 54);
            _btnNow.Click += new EventHandler(delegate(object s, EventArgs e) { CopyPix(); });

            _btnCopy = new SNButton();
            _btnCopy.Text = Lang.T("donate.copy");
            _btnCopy.Ghost = true;
            _btnCopy.Font = new Font("Segoe UI", 11.5f);
            _btnCopy.Bounds = new Rectangle(224, 196, 376, 50);
            _btnCopy.Click += new EventHandler(delegate(object s, EventArgs e) { CopyPix(); });

            _btnDiscord = new SNButton();
            _btnDiscord.Text = Lang.T("donate.discord");
            _btnDiscord.Ghost = true;
            _btnDiscord.Font = new Font("Segoe UI", 11.5f);
            _btnDiscord.Bounds = new Rectangle(224, 254, 376, 50);
            _btnDiscord.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                try { Process.Start(Brand.Discord); } catch { }
            });

            Controls.Add(_btnNow);
            Controls.Add(_btnCopy);
            Controls.Add(_btnDiscord);
            Controls.Add(_btnClose);

            KeyDown += new KeyEventHandler(delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); });
            BuildStatic();
        }

        private void CopyPix()
        {
            try
            {
                Clipboard.SetText(Brand.PixPayload());
                _status = Lang.T("donate.copied");
            }
            catch { _status = Lang.T("donate.failed"); }
            Invalidate();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1) m.Result = (IntPtr)2;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // QR Code sobre um quadrado claro, como no site
            Rectangle qr = new Rectangle(40, 134, 164, 164);
            using (GraphicsPath p = Draw.Round(qr, 18))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(246, 255, 255, 255))) g.FillPath(b, p);
            Image img = Brand.PixQr();
            if (img != null) g.DrawImage(img, new Rectangle(qr.X + 8, qr.Y + 8, qr.Width - 16, qr.Height - 16));

            using (Font fk = new Font("Segoe UI", 10f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, Lang.F("donate.key", Brand.PixKey), fk, Color.FromArgb(230, 230, 222, 248), new Rectangle(40, 306, 560, 24), sf);

            using (Font fs = new Font("Segoe UI", 9.5f))
            using (StringFormat sf = Wrap())
                Draw.Text(g, Lang.T("donate.scan"), fs, Color.FromArgb(196, 188, 178, 210), new Rectangle(40, 332, 556, 44), sf);

            if (_status.Length > 0)
            {
                using (Font fs = new Font("Segoe UI", 9.5f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, _status, fs, Color.FromArgb(242, 186, 156, 255), new Rectangle(40, 382, 560, 26), sf);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_static == null) BuildStatic();
            if (_static != null) e.Graphics.DrawImageUnscaled(_static, 0, 0);
        }

        /// <summary>Fundo, cartao de vidro, logo e textos fixos (desenhados uma vez).</summary>
        private void BuildStatic()
        {
            if (_static != null) _static.Dispose();
            _static = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(_static))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Bitmap bd = Draw.Backdrop(Width, Height);
                if (bd != null) g.DrawImageUnscaled(bd, 0, 0);
                else using (SolidBrush b = new SolidBrush(Brand.Bg)) g.FillRectangle(b, 0, 0, Width, Height);
                Draw.GlassCard(g, new Rectangle(14, 14, Width - 28, Height - 28), 24, 54);

                Image logo = Brand.Logo();
                Rectangle lr = new Rectangle(38, 34, 64, 64);
                if (logo != null)
                {
                    GraphicsState st = g.Save();
                    using (GraphicsPath gp = Draw.Round(lr, 18)) { g.SetClip(gp, CombineMode.Intersect); g.DrawImage(logo, lr); }
                    g.Restore(st);
                }
                using (GraphicsPath lp = Draw.Round(lr, 18))
                using (Pen pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1.3f)) g.DrawPath(pen, lp);

                using (Font ft = new Font("Segoe UI Semibold", 19f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, Lang.T("menu.apoie"), ft, Color.White, new Rectangle(120, 30, 400, 34), sf);

                using (Font fv = new Font("Segoe UI", 10.5f))
                using (StringFormat sf = Wrap())
                    Draw.Text(g, Lang.T("donate.sub"), fv, Color.FromArgb(228, 218, 210, 242), new Rectangle(121, 66, 462, 58), sf);
            }
            AssignDonateBacking();
            Invalidate();
        }

        /// <summary>Texto com quebra de linha (o Align padrao desenha em linha unica).</summary>
        private static StringFormat Wrap()
        {
            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Near;
            sf.LineAlignment = StringAlignment.Near;
            sf.Trimming = StringTrimming.EllipsisWord;
            return sf;
        }

        private void AssignDonateBacking()
        {
            foreach (Control c in Controls)
            {
                SNButton b = c as SNButton;
                if (b != null) { b.Backing = _static; b.Invalidate(); }
            }
        }
    }

    internal class MsgWindow : NativeWindow
    {
        public event Action<int> HotKey;
        public MsgWindow()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = "SnoopWinZonesHost";
            cp.ExStyle = 0x80;
            CreateHandle(cp);
        }
        public event Action ShowRequested;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && HotKey != null) HotKey(m.WParam.ToInt32());
            else if (ShowRequested != null && Program.ShowMessage != 0 && (uint)m.Msg == Program.ShowMessage) ShowRequested();
            base.WndProc(ref m);
        }
    }

    internal class App : ApplicationContext
    {
        private readonly Config _cfg;
        private readonly MsgWindow _msg;
        private readonly NotifyIcon _tray;
        private readonly string _dir;
        private List<Mon> _mons;
        private Overlay _overlay;
        private Overlay _base;

        private void CloseBase()
        {
            try { if (_base != null) { _base.Close(); _base = null; } } catch { }
        }
        private IntPtr _mouseHook = IntPtr.Zero;
        private Win32.HookProc _mouseProc;
        private bool _dragging;
        private IntPtr _dragWnd = IntPtr.Zero;
        private IntPtr _targetWnd = IntPtr.Zero;
        private Point _dragStart;
        private Rectangle _dragRect;
        private DateTime _lastHover = DateTime.MinValue;
        private readonly HashSet<IntPtr> _seen = new HashSet<IntPtr>();
        private readonly System.Windows.Forms.Timer _timer;
        private readonly System.Windows.Forms.Timer _idleTimer;
        private readonly System.Windows.Forms.Timer _snapTimer;
        private IntPtr _pendingTarget = IntPtr.Zero;
        private Mon _pendingMon;
        private Rectangle _pendingRect = Rectangle.Empty;
        private IntPtr _moveHook = IntPtr.Zero;
        private Win32.WinEventProc _moveProc;
        private readonly HashSet<IntPtr> _placed = new HashSet<IntPtr>();
        private UpdateForm _updateForm;
        private int _ticks;
        private bool _updateChecked;
        private bool _manualUpdate;
        // gancho de mouse roda na thread da UI: tudo que for pesado e' jogado na fila
        private readonly System.Windows.Forms.Control _sync = new System.Windows.Forms.Control();
        private Point _pendingPt;
        private Point _initialHover = Point.Empty;
        private Point _lastHoverPt = Point.Empty;
        private bool _dragPending;
        private IntPtr _movingHwnd = IntPtr.Zero;
        private IntPtr _moveStartHook = IntPtr.Zero;
        private Win32.WinEventProc _moveStartProc;
        private System.Windows.Forms.Timer _hotTimer;   // animacao da zona ativa (fora do gancho)
        private bool _hotPending;
        private bool _hotNoZone;
        private Point _hotPt;

        private ContextMenuStrip _menu;

        private void Log(string s) { Program.Log(s); }

        public App()
        {
            _dir = Program.DataDir;
            Directory.CreateDirectory(_dir);
            string cfgPath = Path.Combine(_dir, "config.txt");
            try
            {
                string oldCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Zonas", "config.txt");
                if (!File.Exists(cfgPath) && File.Exists(oldCfg)) File.Copy(oldCfg, cfgPath);
            }
            catch { }
            _cfg = new Config(cfgPath);
            if (_cfg.Language == null || _cfg.Language.Length == 0) _cfg.Language = Lang.SystemDefault();
            Lang.Set(_cfg.Language);
            _mons = Monitors.All();

            IntPtr syncHandle = _sync.Handle;   // cria o handle usado para jogar trabalho na fila
            _msg = new MsgWindow();
            _msg.HotKey += new Action<int>(OnHotKey);
            _msg.ShowRequested += new Action(delegate { OpenConfig(); });
            uint mods = 0x2 | 0x1;
            Log("hk Z=" + Win32.RegisterHotKey(_msg.Handle, 1, mods, 0x5A));
            for (int i = 0; i < 9; i++) Log("hk " + (i + 1) + "=" + Win32.RegisterHotKey(_msg.Handle, 2 + i, mods, (uint)(0x31 + i)));
            Log("hk P=" + Win32.RegisterHotKey(_msg.Handle, 11, mods, 0x50));
            Log("hk R=" + Win32.RegisterHotKey(_msg.Handle, 12, mods, 0x52));
            Log("hk C=" + Win32.RegisterHotKey(_msg.Handle, 13, mods, 0x43));

            _mouseProc = new Win32.HookProc(MouseProc);
            _mouseHook = Win32.SetWindowsHookEx(14, _mouseProc, Win32.GetModuleHandle(null), 0);
            Log("mouse hook=" + (_mouseHook != IntPtr.Zero) + " err=" + Marshal.GetLastWin32Error());

            _moveProc = new Win32.WinEventProc(MoveEnd);
            _moveHook = Win32.SetWinEventHook(Win32.EVENT_SYSTEM_MOVESIZEEND, Win32.EVENT_SYSTEM_MOVESIZEEND, IntPtr.Zero, _moveProc, 0, 0, 0);
            Log("move hook=" + (_moveHook != IntPtr.Zero));
            _moveStartProc = new Win32.WinEventProc(MoveStart);
            _moveStartHook = Win32.SetWinEventHook(Win32.EVENT_SYSTEM_MOVESIZESTART, Win32.EVENT_SYSTEM_MOVESIZESTART, IntPtr.Zero, _moveStartProc, 0, 0, 0);
            Log("move start hook=" + (_moveStartHook != IntPtr.Zero));

            Log("versao " + Brand.Version + " em " + Application.ExecutablePath);

            _tray = new NotifyIcon();
            _tray.Icon = Brand.AppIcon();
            _tray.Text = Brand.Name + " (Ctrl+Alt+Z)";
            _tray.Visible = true;
            ContextMenuStrip menu = BuildMenu();
            _menu = menu;
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += new EventHandler(delegate(object s, EventArgs e) { ShowOverlay(Overlay.ModePick); });
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 900;
            _timer.Tick += new EventHandler(delegate(object s, EventArgs e)
            {
                _ticks++;
                // durante um arraste nada disso e' util e cada verificacao rouba quadros da animacao
                if (_dragging) return;
                int t0 = Environment.TickCount;
                try { CheckNewWindows(); } catch (Exception ex) { Log("pins err " + ex.Message); }
                try { RestorePlacements(); } catch (Exception ex2) { Log("restore err " + ex2.Message); }
                try { KeepPlacementsInSync(); } catch (Exception ex3) { Log("sync err " + ex3.Message); }
                HandleUpdates();
                int dt = unchecked(Environment.TickCount - t0);
                if (dt > 150) Log("tick lento " + dt + "ms");
            });
            _timer.Start();

            // sem arraste em andamento: fecha o overlay de arraste e devolve a superficie
            _idleTimer = new System.Windows.Forms.Timer();
            _idleTimer.Interval = 1500;
            _idleTimer.Tick += new EventHandler(delegate(object s, EventArgs e)
            {
                if (_dragging) return;
                try
                {
                    if (_overlay != null && _overlay.DragMode)
                    {
                        _overlay.Close();
                        _overlay = null;
                        CloseBase();
                        return;
                    }
                }
                catch (Exception ex) { Log("idle err " + ex.Message); }
            });
            _idleTimer.Start();

            // animacao da zona ativa: roda na fila da UI, nunca dentro do gancho do mouse
            _hotTimer = new System.Windows.Forms.Timer();
            _hotTimer.Interval = 12;
            _hotTimer.Tick += new EventHandler(delegate(object s, EventArgs e) { HotAnimTick(); });

            _snapTimer = new System.Windows.Forms.Timer();
            _snapTimer.Interval = 180;
            _snapTimer.Tick += new EventHandler(delegate(object s, EventArgs e)
            {
                _snapTimer.Stop();
                if (_pendingTarget != IntPtr.Zero && !_pendingRect.IsEmpty)
                    SnapRect(_pendingTarget, _pendingRect);
                _pendingTarget = IntPtr.Zero;
                _pendingMon = null;
                _pendingRect = Rectangle.Empty;
            });
        }

        private void OnHotKey(int id)
        {
            Log("hotkey " + id);
            if (id == 1) { ShowOverlay(Overlay.ModePick); return; }
            if (id >= 2 && id <= 10) { SnapActiveToZone(id - 2); return; }
            if (id == 11) { PinActive(); return; }
            if (id == 12) { ReapplyAll(); return; }
            if (id == 13) { OpenConfig(); return; }
        }

        private void ShowOverlay(int mode)
        {
            try
            {
                if (_overlay != null) { _overlay.Close(); _overlay = null; }
                CloseBase();
                _mons = Monitors.All();
                bool dragMode = mode == Overlay.ModeDrag;
                _targetWnd = Win32.GetForegroundWindow();
                if (!dragMode && !Win32.IsCandidate(_targetWnd)) _targetWnd = IntPtr.Zero;
                Overlay o = new Overlay(_mons, _cfg, mode);
                if (dragMode)
                {
                    // camada de baixo: veu + contorno de todas as zonas, pintada uma vez so'
                    Overlay b = new Overlay(_mons, _cfg, mode);
                    b.Kind = Overlay.KindBase;
                    b.Frost = null;
                    b.Show();
                    _base = b;
                    // camada de cima: so' a zona ativa, numa janela do tamanho dela
                    o.Kind = Overlay.KindHot;
                    o.Frost = null;
                    o.DragWin = Win32.FrameRect(_dragWnd);
                    o.Bounds = new Rectangle(Cursor.Position.X, Cursor.Position.Y, 46, 46);
                }
                else o.Frost = Overlay.Shoot();
                if (dragMode && !_initialHover.IsEmpty) { o.InitialHover = _initialHover; _initialHover = Point.Empty; }
                o.Picked += new Action<Mon, Rectangle>(delegate(Mon m, Rectangle rect)
                {
                    IntPtr target = dragMode ? _dragWnd : _targetWnd;
                    if (target == IntPtr.Zero) return;
                    SnapRect(target, rect);
                });
                o.FormClosed += new FormClosedEventHandler(delegate(object s, FormClosedEventArgs e) { if (ReferenceEquals(_overlay, o)) _overlay = null; });
                _overlay = o;
                if (!dragMode) { o.Show(); o.Activate(); o.SetHover(Cursor.Position); }
                else o.SetHover(Cursor.Position);   // a camada quente aparece so' quando ha' zona
            }
            catch (Exception ex) { Log("overlay err " + ex); }
        }

        private void SnapActiveToZone(int zone)
        {
            _mons = Monitors.All();
            IntPtr h = Win32.GetForegroundWindow();
            Log("snap zone=" + zone + " fg=" + h + " cand=" + Win32.IsCandidate(h));
            if (!Win32.IsCandidate(h)) return;
            // o overlay nao aparece no Alt+Tab, mas se acontecer o atalho moveria o veu
            if (_overlay != null && h == _overlay.Handle && _dragWnd != IntPtr.Zero && Win32.IsWindow(_dragWnd)) h = _dragWnd;
            Mon m = Monitors.FromWindow(_mons, h);
            SnapWindow(h, m, zone);
        }

        private void SnapWindow(IntPtr h, Mon m, int zone)
        {
            if (h == IntPtr.Zero || m == null) return;
            List<Rectangle> zs = _cfg.For(m.Device).Compute(m.Bounds);
            if (zone < 0 || zone >= zs.Count) return;
            SnapRect(h, zs[zone]);
        }

        private void SnapRect(IntPtr h, Rectangle r)
        {
            if (h == IntPtr.Zero || r.IsEmpty) return;
            Log("  -> " + r);
            // pedido do usuario (zona, atalho, arraste ou reaplicacao): a janela vai para a
            // zona mesmo que a memoria de posicao mandasse outro lugar, e o que fica gravado
            // e' a zona, nao o retangulo que ela tinha antes de deslizar ate' la
            _userSnap[h] = unchecked((long)Environment.TickCount);
            SnapAnimated(h, r);
            Win32.NoteMove(h);
            _lastUserMove = unchecked((long)Environment.TickCount);
            RecordPlacement(h);
        }

        // animacao do encaixe: a janela desliza ate a zona em ~110 ms, com ease-out.
        // sem isso ela "pisca" no lugar novo e parece travada
        private readonly Dictionary<IntPtr, int> _snapGen = new Dictionary<IntPtr, int>();
        private System.Windows.Forms.Timer _snapAnimTimer;

        private System.Windows.Forms.Timer SnapAnimTimer
        {
            get
            {
                if (_snapAnimTimer == null)
                {
                    _snapAnimTimer = new System.Windows.Forms.Timer();
                    _snapAnimTimer.Interval = 12;
                    _snapAnimTimer.Tick += new EventHandler(delegate(object s, EventArgs e) { SnapAnimTick(); });
                }
                return _snapAnimTimer;
            }
        }

        private void SnapAnimated(IntPtr h, Rectangle target)
        {
            if (!Win32.IsCandidate(h)) { Win32.Snap(h, target); return; }
            int gen;
            if (!_snapGen.TryGetValue(h, out gen)) gen = 0;
            gen++;
            _snapGen[h] = gen;
            System.Windows.Forms.Timer timer = SnapAnimTimer;
            if (!timer.Enabled) timer.Start();
            SnapAnimItem it = new SnapAnimItem();
            it.Gen = gen;
            it.Target = target;
            it.From = Win32.FrameRect(h);
            it.FromZoomed = Win32.IsZoomed(h);
            it.Anim = _snapJob.Count < 3 && it.From.Width > 60 && it.From.Height > 60;
            it.Start = Environment.TickCount;
            it.User = IsUserSnap(h);
            _snapJob[h] = it;
            if (!it.Anim) Win32.Snap(h, target);
        }

        private class SnapAnimItem
        {
            public int Gen;
            public Rectangle From, Target;
            public bool FromZoomed, Anim;
            public int Start;
            public bool User;
        }

        private readonly Dictionary<IntPtr, SnapAnimItem> _snapJob = new Dictionary<IntPtr, SnapAnimItem>();

        private void SnapAnimTick()
        {
            try
            {
                if (_snapJob.Count == 0) { _snapAnimTimer.Stop(); return; }
                List<IntPtr> done = null;
                foreach (KeyValuePair<IntPtr, SnapAnimItem> kv in new List<KeyValuePair<IntPtr, SnapAnimItem>>(_snapJob))
                {
                    IntPtr h = kv.Key;
                    SnapAnimItem it = kv.Value;
                    int g;
                    bool known = _snapGen.TryGetValue(h, out g);
                    if (!known || g != it.Gen || !Win32.IsWindow(h)) { if (done == null) done = new List<IntPtr>(); done.Add(h); continue; }
                    double t = (Environment.TickCount - it.Start) / 110.0;
                    if (!it.Anim || t >= 1 || !Win32.IsCandidate(h))
                    {
                        Win32.Snap(h, it.Target);
                        if (done == null) done = new List<IntPtr>(); done.Add(h);
                        // a janela so' chega na zona no fim da animacao (~110 ms): sem isso a
                        // primeira verificacao depois da solta gravava o retangulo do comeco
                        if (it.User) NoteSnapDone(h, it.Target);
                        continue;
                    }
                    double e = 1 - Math.Pow(1 - t, 3);   // ease-out
                    Rectangle to = new Rectangle(
                        it.From.X + (int)Math.Round((it.Target.X - it.From.X) * e),
                        it.From.Y + (int)Math.Round((it.Target.Y - it.From.Y) * e),
                        it.From.Width + (int)Math.Round((it.Target.Width - it.From.Width) * e),
                        it.From.Height + (int)Math.Round((it.Target.Height - it.From.Height) * e));
                    Win32.ShowFrame(h, to);
                }
                if (done != null) foreach (IntPtr h in done) { _snapJob.Remove(h); _snapGen.Remove(h); }
                if (_snapJob.Count == 0) _snapAnimTimer.Stop();
            }
            catch (Exception ex) { Log("snap anim err " + ex.Message); try { _snapJob.Clear(); } catch { _snapAnimTimer.Stop(); } }
        }

        private void MoveEnd(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            try
            {
                if (idObject != 0 || hwnd == IntPtr.Zero) return;
                if (_movingHwnd == hwnd) _movingHwnd = IntPtr.Zero;
                Win32.NoteMove(hwnd);
                _lastUserMove = unchecked((long)Environment.TickCount);
                if (!Win32.IsCandidate(hwnd)) return;
                _posCheck.Remove(hwnd);        // rede de seguranca reprocessa a janela nova
                RecordPlacement(hwnd);
                AfterUserMove(hwnd);
            }
            catch (Exception ex) { Log("move end err " + ex.Message); }
        }

        private void RecordPlacement(IntPtr h)
        {
            try
            {
                RecordPlacementCore(h);
                // gravou: a janela parou num lugar novo, o encaixe nao tem motivo para puxa-la
                // de volta para o que estava escrito antes
                Win32.NoteMove(h);
            }
            catch (Exception ex) { Log("record err " + ex.Message); }
        }

        /// <summary>Instante do ultimo movimento feito pelo usuario. Janela mexida depois disso
        /// guarda a posicao atual em vez de ser empurrada de volta para a ultima salva.</summary>
        private long _lastUserMove;

        /// <summary>Instante do ultimo pedido explicito do usuario (zona, atalho, arraste) para
        /// cada janela. Atalho de zona e arraste podem cair no mesmo tick, e o encaixe nao
        /// pode ser desfeito por a memoria ter achado o novo lugar "recente".</summary>
        private readonly Dictionary<IntPtr, long> _userSnap = new Dictionary<IntPtr, long>();

        // enquanto a janela desliza ate' a zona, a memoria grava o destino (e nao o retangulo
        // do meio do caminho), e a verificacao de posicao ignora a janela ate' ela assentar
        private readonly Dictionary<IntPtr, Rectangle> _snapDone = new Dictionary<IntPtr, Rectangle>();

        private bool IsUserSnap(IntPtr h)
        {
            long t;
            if (!_userSnap.TryGetValue(h, out t)) return false;
            return unchecked(Environment.TickCount - t) < 1500;
        }

        private void NoteSnapDone(IntPtr h, Rectangle target)
        {
            if (h == IntPtr.Zero || target.IsEmpty) return;
            _snapDone[h] = target;
            _posCheck.Remove(h);
            if (_snapDone.Count > 200) _snapDone.Clear();
        }

        private void RecordPlacementCore(IntPtr h)
        {
            if (h == IntPtr.Zero || !_cfg.RememberPositions) return;
            if (Win32.IsZoomed(h) || Win32.IsIconic(h)) return;
            string exe = Win32.ExeOf(h);
            if (exe.Length == 0) return;
            Mon m = null;
            Rectangle r;
            Rectangle fim;
            if (_snapDone.TryGetValue(h, out fim))
            {
                // a janela acabou de ser encaixada: vale o destino, mesmo que o SetWindowPos
                // ainda esteja concluindo (quando veio de uma maximizada, por exemplo)
                r = fim;
                m = Monitors.FromWindow(_mons, h);
                if (m == null || m.Bounds.IsEmpty) foreach (Mon mm in _mons) if (mm.Bounds.Contains(new Point(r.X + r.Width / 2, r.Y + r.Height / 2))) { m = mm; break; }
            }
            else
            {
                m = Monitors.FromWindow(_mons, h);
                if (m == null) return;
                r = Win32.FrameRect(h);
            }
            if (m == null) return;
            if (r.Width < 120 || r.Height < 80) return;
            if (_cfg.RememberPosition(exe, Win32.Title(h), m.Device, Layouts.Normalize(m.Bounds, r)))
                Log("lembrar " + exe + " \"" + Win32.Title(h) + "\" -> " + r);
        }

        /// <summary>Fim do arraste/redimensionamento: reencaixa na hora os programas fixados.
        /// Sair de uma zona (ou redimensionar) NAO reencaixa mais, senao a memoria de posicao
        /// era desfeita a cada movimento e a janela sempre voltava para a zona.</summary>
        private void AfterUserMove(IntPtr h)
        {
            _posCheck.Remove(h);               // a janela vai para outro lugar: reprocessar
            if (IsUserSnap(h)) return;         // encaixada sozinha pelo app: nao reencaixar por cima
            if (_cfg.Pins.Count == 0) return;
            string exe = Win32.ExeOf(h);
            if (exe.Length == 0) return;
            Mon m = Monitors.FromWindow(_mons, h);
            if (m == null) return;
            Rectangle r = Win32.Rect(h);
            Point c = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            List<Rectangle> zs = _cfg.For(m.Device).Compute(m.Bounds);
            int zona = -1;
            for (int i = 0; i < zs.Count; i++) if (zs[i].Contains(c)) { zona = i; break; }
            foreach (Pin p in _cfg.Pins)
            {
                if (!string.Equals(p.Exe, exe, StringComparison.OrdinalIgnoreCase)) continue;
                // arrastou dentro da mesma zona: pequeno ajuste, mas continua onde o usuario
                // deixou; arrastou para outra zona: passa a ser essa a zona fixada
                if (zona >= 0 && zona != p.Zone)
                {
                    p.Zone = zona;
                    _cfg.Save();
                }
                if (zona >= 0) return;
                SnapWindow(h, m, p.Zone);
                return;
            }
        }

        /// <summary>A janela de configuracao esta aberta o tempo todo para o app (ela nao e'
        /// candidata enquanto visivel), entao era a unica que nunca era lembrada. No fechar a
        /// ultima posicao (e o tamanho) passa a ser a guardada, ao lado de todas as outras.</summary>
        private void RememberClosedForm(Form f)
        {
            try
            {
                if (!_cfg.RememberPositions || f == null) return;
                if (f.WindowState != FormWindowState.Normal) return;
                Rectangle r = Win32.FrameRect(f.Handle);
                if (r.Width < 120 || r.Height < 80) return;
                Mon m = Monitors.FromWindow(_mons, f.Handle);
                if (m == null) return;
                Rectangle norm = Layouts.Normalize(m.Bounds, r);
                // a proxima verificacao do Windows nao deve reverter o que acabou de ser gravado
                Win32.NoteMove(f.Handle);
                _userSnap[f.Handle] = unchecked((long)Environment.TickCount);
                _posCheck.Remove(f.Handle);
                string exe = Win32.ExeOf(f.Handle);
                if (exe.Length == 0) exe = Path.GetFileName(Application.ExecutablePath);
                if (_cfg.RememberPosition(exe, Win32.Title(f.Handle), m.Device, norm))
                    Log("lembrar config -> " + r);
            }
            catch (Exception ex) { Log("remember config err " + ex.Message); }
        }

        private void RestorePlacements()
        {
            if (!_cfg.RememberPositions || _cfg.Positions.Count == 0) return;
            _tickNow = unchecked((long)Environment.TickCount);
            // remove handles de janelas que ja fecharam (antes limpava tudo a cada 5 min,
            // o que reencaixava janelas no meio do uso e dava a sensacao de travamento)
            if (_placed.Count > 0)
            {
                List<IntPtr> mortas = null;
                foreach (IntPtr hp in _placed)
                {
                    if (!Win32.IsWindow(hp)) { if (mortas == null) mortas = new List<IntPtr>(); mortas.Add(hp); }
                }
                if (mortas != null) foreach (IntPtr hp in mortas) _placed.Remove(hp);
            }
            IntPtr movendo = _movingHwnd;
            // janela arrastada pelo usuario DEPOIS da ultima verificacao guarda essa posicao
            // em vez de voltar para a ultima salva. Janela criada/restaurada pelo Windows,
            // aberta em outro canto ou que trocou de tamanho continua indo para a lembrada
            long movido = _lastUserMove;
            Win32.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (h == movendo) return true;               // nao mexer no que o usuario esta arrastando
                if (_snapJob.ContainsKey(h)) return true;    // encaixando agora: resultado definido
                if (IsUserSnap(h)) return true;              // o usuario mandou para a zona; o encaixe comeca em instantes
                if (!Win32.IsCandidate(h)) return true;
                if (_placed.Contains(h)) return true;
                if (Win32.IsZoomed(h) || Win32.IsIconic(h)) return true;
                _placed.Add(h);
                string exe = Win32.ExeOf(h);
                if (exe.Length == 0) return true;
                Placement p = _cfg.FindPlacement(exe, Win32.Title(h));
                if (p == null) return true;
                if (_lastUserMove >= _posCheckTick && Win32.MovedSince(h, movido)) { RecordPlacement(h); return true; }
                Mon m = null;
                foreach (Mon mm in _mons) if (mm.Device == p.Device) { m = mm; break; }
                if (m == null) return true;
                List<Rectangle> one = new List<Rectangle>();
                one.Add(p.R);
                Rectangle target = Layouts.Canvas(m.Bounds, one)[0];
                Rectangle cur = Win32.Rect(h);
                if (Math.Abs(cur.X - target.X) < 3 && Math.Abs(cur.Y - target.Y) < 3 && Math.Abs(cur.Width - target.Width) < 3) return true;
                // escrito agora (arraste do usuario, ou a rede de seguranca viu a janela parada
                // num canto novo): a posicao gravada ja e' esta. Encaixar de novo devolveria a
                // janela para onde ela estava antes do arraste, que era exatamente o bug de
                // lembrar a posicao errada
                if (Win32.MovedSince(h, _posCheckTick)) return true;
                // janela que recusou o encaixe agora (o Chrome reencaixa depois de um instante):
                // insiste por alguns segundos em vez de desistir para sempre, mas sem inundar o log
                long falhou;
                if (_restoreFails.TryGetValue(h, out falhou) && unchecked(_tickNow - falhou) < 6000 && Win32.MovedSince(h, falhou)) return true;
                // a janela pode ter sido fechada/criada de novo entre a listagem e o SetWindowPos
                // (o Chrome faz isso ao trocar de janela). Sem conferir a volta, o app achava
                // que tinha encaixado, tentava de novo 900 ms depois e ainda gravava a posicao
                Log("restore " + exe + " \"" + Win32.Title(h) + "\" -> " + target);
                if (!Win32.Snap(h, target))
                {
                    _placed.Remove(h);
                    _restoreFails[h] = _tickNow;
                    Log("  restore falhou (janela sumiu?)");
                }
                else _restoreFails.Remove(h);
                return true;
            }, IntPtr.Zero);
        }

        /// <summary>Rede de seguranca do "lembrar onde a janela foi arrastada": a posicao
        /// gravada tem que acompanhar o que esta na tela. Se a janela mudou de lugar por um
        /// caminho que nao dispara arraste (setas do Windows, Win+setas, menu do sistema) ou
        /// se um restore antigo a jogou para outro ponto, a posicao atual passa a ser a
        /// lembrada. O arquivo so e' regravado quando o retangulo muda de verdade.</summary>
        private readonly Dictionary<IntPtr, Rectangle> _posCheck = new Dictionary<IntPtr, Rectangle>();

        /// <summary>Ultima vez que uma janela foi vista numa posicao nova. O encaixe (atalho)
        /// pode chegar no mesmo tick e nao pode ser desfeito por um move antigo.</summary>
        private long _posCheckTick;

        // ultima vez que o encaixe de uma janela falhou (ela recusou a posicao): evita repetir
        // o SetWindowPos a cada 900 ms numa janela que nao aceita, mas ainda tenta de novo se
        // ela se mexer outra vez
        private readonly Dictionary<IntPtr, long> _restoreFails = new Dictionary<IntPtr, long>();
        private long _tickNow;

        private void KeepPlacementsInSync()
        {
            _posCheckTick = unchecked((long)Environment.TickCount);
            if (!_cfg.RememberPositions) return;
            IntPtr movendo = _movingHwnd;
            List<IntPtr> vivos = new List<IntPtr>();
            Win32.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (h == movendo) return true;
                // indo para uma zona agora: o lugar de onde ela saiu nao pode ser "lembrado"
                if (_snapJob.ContainsKey(h) || IsUserSnap(h)) return true;
                if (!Win32.IsCandidate(h)) return true;
                if (Win32.IsZoomed(h) || Win32.IsIconic(h)) return true;
                Rectangle r = Win32.FrameRect(h);
                if (r.Width <= 0 || r.Height <= 0) return true;
                string exe = Win32.ExeOf(h);
                if (exe.Length == 0) return true;
                vivos.Add(h);
                // so' grava o que nesta verificacao esta parado no mesmo lugar. Sem isso a janela
                // que estava chegando a um lugar (ou que outra janela do mesmo programa acabou
                // de sobrescrever) era gravada a cada 900 ms e a memoria ficava alternando entre
                // duas zonas duas vezes por segundo
                Rectangle prev;
                bool conhecido = _posCheck.TryGetValue(h, out prev);
                bool mudou = !conhecido || prev.X != r.X || prev.Y != r.Y || prev.Width != r.Width || prev.Height != r.Height;
                if (mudou)
                {
                    // primeira vez aqui ou mexida desde a ultima verificacao: guarda o retangulo
                    // novo e espera a proxima, para nao gravar um lugar de passagem (janela
                    // abrindo, encaixe a caminho, o usuario ainda arrastando)
                    _posCheck[h] = r;
                    _posCheckTick = unchecked((long)Environment.TickCount);
                    return true;
                }
                // parada no mesmo lugar em duas verificacoes seguidas: a posicao atual passa a
                // ser a lembrada. Nao olha o que esta gravado: quem manda e' onde a janela esta',
                // senao um restore antigo (ou um arraste que o app nao viu) deixava a memoria
                // presa na zona antiga e a janela voltava para ela na proxima vez que abria
                RecordPlacement(h);
                return true;
            }, IntPtr.Zero);
            if (_posCheck.Count > 0)
            {
                List<IntPtr> mortas = null;
                foreach (IntPtr hp in _posCheck.Keys)
                {
                    if (!vivos.Contains(hp)) { if (mortas == null) mortas = new List<IntPtr>(); mortas.Add(hp); }
                }
                if (mortas != null) foreach (IntPtr hp in mortas) _posCheck.Remove(hp);
            }
        }

        private void CheckUpdatesNow()
        {
            _manualUpdate = true;
            Updater.Recheck(true);
        }

        private void HandleUpdates()
        {
            if (!_updateChecked && _ticks > 14) { _updateChecked = true; Updater.BeginCheck(); }
            if (!Updater.Done) return;
            Updater.Done = false;
            bool manual = Updater.Manual || _manualUpdate;
            Updater.Manual = false;
            _manualUpdate = false;
            if (Updater.Latest != null)
            {
                if (_updateForm != null && !_updateForm.IsDisposed) { _updateForm.Activate(); return; }
                try
                {
                    _updateForm = new UpdateForm();
                    _updateForm.FormClosed += new FormClosedEventHandler(delegate(object s, FormClosedEventArgs e) { _updateForm = null; });
                    _updateForm.Show();
                }
                catch (Exception ex) { Log("update form err " + ex.Message); }
            }
            else if (manual)
            {
                _tray.ShowBalloonTip(3000, Brand.Name, Lang.F("tip.uptodate", Brand.Version), ToolTipIcon.Info);
            }
        }

        private ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.BackColor = Brand.Card;
            menu.ForeColor = Brand.Text;
            menu.RenderMode = ToolStripRenderMode.System;
            menu.Font = new Font("Segoe UI", 9f);
            menu.Items.Add(Lang.T("menu.config"), null, new EventHandler(delegate(object s, EventArgs e) { OpenConfig(); }));
            menu.Items.Add(Lang.T("menu.reapply"), null, new EventHandler(delegate(object s, EventArgs e) { ReapplyAll(); }));
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem langMenu = new ToolStripMenuItem(Lang.T("language"));
            for (int i = 0; i < Lang.Codes.Length; i++)
            {
                string code = Lang.Codes[i];
                ToolStripMenuItem it = new ToolStripMenuItem(Lang.Names[i]);
                it.Checked = code == Lang.Current;
                it.Click += new EventHandler(delegate(object s, EventArgs e) { SetLanguage(code); });
                langMenu.DropDownItems.Add(it);
            }
            menu.Items.Add(langMenu);
            menu.Items.Add(Lang.T("menu.updates"), null, new EventHandler(delegate(object s, EventArgs e) { CheckUpdatesNow(); }));
            menu.Items.Add(Lang.T("menu.apoie"), null, new EventHandler(delegate(object s, EventArgs e) { OpenDonate(); }));
            menu.Items.Add(Lang.F("menu.about", Brand.Name), null, new EventHandler(delegate(object s, EventArgs e) { About(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Lang.T("menu.exit"), null, new EventHandler(delegate(object s, EventArgs e) { Quit(); }));
            return menu;
        }
        private void SetLanguage(string code)
        {
            try
            {
                _cfg.Language = Lang.Normalize(code);
                Lang.Set(_cfg.Language);
                _cfg.Save();
                Log("idioma " + Lang.Current);
                // recria o menu do tray no novo idioma
                if (_menu != null) { _tray.ContextMenuStrip = null; _menu.Dispose(); _menu = null; }
                ContextMenuStrip menu = BuildMenu();
                _tray.ContextMenuStrip = menu;
                _menu = menu;
                _tray.Text = Brand.Name + " (Ctrl+Alt+Z)";
            }
            catch (Exception ex) { Log("lang err " + ex.Message); }
        }

        private DonateForm _donate;

        private void OpenDonate()
        {
            try
            {
                if (_donate != null && !_donate.IsDisposed) { _donate.Activate(); return; }
                _donate = new DonateForm();
                _donate.Show();
            }
            catch (Exception ex) { Log("donate err " + ex.Message); }
        }

        private void About()
        {
            string text = Brand.Name + "  v" + Brand.Version + "\n\n" + Lang.T("about.body") + "\n" + Brand.Site;
            MessageBox.Show(text, Lang.F("menu.about", Brand.Name), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Move a janela de configuracao para a posicao lembrada quando foi fechada.
        /// O formulario reajusta o lugar ao aplicar a escala e o Windows reposiciona a janela
        /// logo depois de aparecer, entao conferimos por alguns instantes em vez de uma vez.</summary>
        private void RestoreFormPlacement(Form f)
        {
            if (f == null || f.IsDisposed) return;
            int left = 6;
            System.Windows.Forms.Timer t = null;
            t = new System.Windows.Forms.Timer();
            t.Interval = 250;
            int forced = 0;
            t.Tick += new EventHandler(delegate(object s, EventArgs e)
            {
                left--;
                if (f.IsDisposed || left <= 0) { t.Stop(); t.Dispose(); return; }
                try
                {
                    // mesma chave que RecordPlacement/RememberClosedForm usam: exe + titulo
                    Placement p = _cfg.FindPlacement(Path.GetFileName(Application.ExecutablePath), Win32.Title(f.Handle));
                    if (p == null) return;
                    Mon m = null;
                    foreach (Mon mm in _mons) if (mm.Device == p.Device) { m = mm; break; }
                    if (m == null) return;
                    List<Rectangle> one = new List<Rectangle>();
                    one.Add(p.R);
                    // o lugar lembrado e' absoluto: quando o Windows entrega ao Windows Forms um
                    // retangulo escalado (monitor virtual), Canvas() tambem escalaria o tamanho;
                    // forcamos o tamanho lembrado e deixamos so' o lugar sair do Canvas
                    Rectangle target = Layouts.Canvas(m.Bounds, one)[0];
                    target.Width = Math.Max(320, Math.Min(target.Width, m.Bounds.Width));
                    target.Height = Math.Max(240, Math.Min(target.Height, m.Bounds.Height));
                    Rectangle cur = Win32.FrameRect(f.Handle);
                    if (cur.IsEmpty) return;
                    bool inPlace = (Math.Abs(cur.X - target.X) <= 2 && Math.Abs(cur.Y - target.Y) <= 2);
                    if (inPlace && forced >= 2) { t.Stop(); t.Dispose(); return; }
                    Log("config para " + target);
                    if (Win32.Snap(f.Handle, target)) forced++;
                }
                catch (Exception ex) { Log("config restore err " + ex.Message); }
            });
            t.Start();
        }

        private ConfigForm _cfgForm;

        private void OpenConfig()
        {
            try
            {
                // se a janela de configuracao ja esta aberta, so traz para a frente
                if (_cfgForm != null && !_cfgForm.IsDisposed)
                {
                    Log("config ja aberta, ativando");
                    if (!_cfgForm.Visible) _cfgForm.Show();
                    if (_cfgForm.WindowState == FormWindowState.Minimized) _cfgForm.WindowState = FormWindowState.Normal;
                    _cfgForm.TopMost = true;
                    _cfgForm.Activate();
                    _cfgForm.TopMost = false;
                    return;
                }
                _mons = Monitors.All();
                Log("abrindo configuracao");
                ConfigForm f = new ConfigForm(_mons, _cfg, new Func<Mon, bool>(OpenCanvasEditor), new Action(CheckUpdatesNow), new Action(ReopenAfterLanguageChange));
                // o fundo agora e desenhado pelo proprio app (liquid glass), sem capturar a tela
                _cfgForm = f;
                f.FormClosed += new FormClosedEventHandler(delegate(object s, FormClosedEventArgs e)
                {
                    if (s != _cfgForm) return;
                    _cfgForm = null;
                    RememberClosedForm((Form)s);
                });
                // traz para a frente mesmo com outra janela em tela cheia no monitor
                f.TopMost = true;
                f.Show();
                f.Activate();
                f.BringToFront();
                f.TopMost = false;
                RestoreFormPlacement(f);
            }
            catch (Exception ex) { Log("config err " + ex.Message); }
        }

        private void ReopenAfterLanguageChange()
        {
            try
            {
                Log("idioma " + Lang.Current);
                if (_menu != null) { _tray.ContextMenuStrip = null; _menu.Dispose(); _menu = null; }
                _menu = BuildMenu();
                _tray.ContextMenuStrip = _menu;
            }
            catch (Exception ex) { Log("lang menu err " + ex.Message); }
            OpenConfig();
        }

        private bool OpenCanvasEditor(Mon m)
        {
            if (m == null) return false;
            try
            {
                Overlay o = new Overlay(_mons, _cfg, Overlay.ModeEdit);
                o.Frost = Overlay.Shoot();
                o.EditBounds = m.Bounds;
                ZoneSet zs = _cfg.For(m.Device);
                List<Rectangle> seed = new List<Rectangle>();
                // parte do que esta na tela: layout Custom salvo ou o layout atual do monitor
                if (zs.Type == "canvas" && zs.Canvas.Count > 0) seed.AddRange(Layouts.Canvas(m.Bounds, zs.Canvas));
                else seed.AddRange(Layouts.Compute(zs, m.Bounds));
                o.SetZones(seed);
                Log("editor open dev=" + m.Device + " seed=" + seed.Count + " type=" + zs.Type);
                bool saved = false;
                o.Edited += new Action<List<Rectangle>>(delegate(List<Rectangle> edited)
                {
                    saved = true;
                    ZoneSet nz = new ZoneSet();
                    nz.Type = "canvas";
                    nz.Gap = zs.Gap;
                    nz.Margin = 0;
                    foreach (Rectangle r in edited) nz.Canvas.Add(Layouts.Normalize(m.Bounds, Layouts.FlushToArea(m.Bounds, r)));
                    nz.N = nz.Canvas.Count < 1 ? 1 : nz.Canvas.Count;
                    _cfg.Set(m.Device, nz);
                    Log("canvas saved zones=" + nz.Canvas.Count + " device=" + m.Device);
                    if (_tray != null) _tray.ShowBalloonTip(2000, Brand.Name, Lang.F("toast.canvas", nz.Canvas.Count), ToolTipIcon.Info);
                });
                o.ShowDialog();
                Log("editor fechado saved=" + saved + " zonas=" + o.ZoneCount);
                return true;
            }
            catch (Exception ex) { Log("editor err " + ex.Message); return false; }
        }

        private void PinActive()
        {
            _mons = Monitors.All();
            IntPtr h = Win32.GetForegroundWindow();
            if (!Win32.IsCandidate(h)) return;
            string exe = Win32.ExeOf(h);
            if (exe.Length == 0) return;
            Mon m = Monitors.FromWindow(_mons, h);
            Rectangle r = Win32.Rect(h);
            List<Rectangle> zs = _cfg.For(m.Device).Compute(m.Bounds);
            int zone = -1;
            for (int i = 0; i < zs.Count; i++) if (zs[i].Contains(new Point(r.X + r.Width / 2, r.Y + r.Height / 2))) { zone = i; break; }
            if (zone < 0) return;
            Pin existing = _cfg.Pins.Find(delegate(Pin p) { return string.Equals(p.Exe, exe, StringComparison.OrdinalIgnoreCase); });
            if (existing != null && existing.Zone == zone)
            {
                _cfg.Unpin(exe);
                _tray.ShowBalloonTip(2000, Brand.Name, Lang.F("toast.unpinned", exe), ToolTipIcon.Info);
                return;
            }
            _cfg.PinExe(exe, m.Device, zone);
            _tray.ShowBalloonTip(2000, Brand.Name, Lang.F("toast.pinned", exe, zone + 1), ToolTipIcon.Info);
        }

        private void ReapplyAll()
        {
            _mons = Monitors.All();
            foreach (Pin p in _cfg.Pins)
            {
                foreach (IntPtr h in WindowsOfExe(p.Exe))
                {
                    Mon m = null;
                    foreach (Mon mm in _mons) if (mm.Device == p.Device) { m = mm; break; }
                    if (m == null) m = Monitors.FromWindow(_mons, h);
                    SnapWindow(h, m, p.Zone);
                }
            }
        }

        private List<IntPtr> WindowsOfExe(string exe)
        {
            List<IntPtr> found = new List<IntPtr>();
            Win32.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Win32.IsCandidate(h)) return true;
                if (string.Equals(Win32.ExeOf(h), exe, StringComparison.OrdinalIgnoreCase)) found.Add(h);
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private void CheckNewWindows()
        {
            if (_cfg.Pins.Count == 0) return;
            foreach (Pin p in _cfg.Pins)
            {
                foreach (IntPtr h in WindowsOfExe(p.Exe))
                {
                    if (_seen.Contains(h)) continue;
                    _seen.Add(h);
                    Mon m = null;
                    foreach (Mon mm in _mons) if (mm.Device == p.Device) { m = mm; break; }
                    if (m == null) m = Monitors.FromWindow(_mons, h);
                    SnapWindow(h, m, p.Zone);
                }
            }
        }

        private IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            int tHook = Environment.TickCount;
            try
            {
                if (nCode >= 0)
                {
                    int msg = wParam.ToInt32();
                    Point pt = new Point(Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4));
                    if (msg == 0x0201)
                    {
                        bool shift = (Win32.GetAsyncKeyState(0x10) & 0x8000) != 0;
                        // com a opcao ligada, arrastar ja' encaixa sem segurar Shift
                        if (!shift && _cfg.SnapOnDrag) shift = true;
                        _dragging = false;
                        if (shift)
                        {
                            Win32.POINT p;
                            p.X = pt.X; p.Y = pt.Y;
                            IntPtr h = Win32.GetAncestor(Win32.WindowFromPoint(p), 2);
                            if (Win32.IsCandidate(h))
                            {
                                _dragWnd = h;
                                _dragStart = pt;
                                _dragRect = Win32.Rect(h);
                                _dragging = true;
                            }
                        }
                    }
                    else if (msg == 0x0200 && _dragging)
                    {
                        // nao fazer nada aqui: so' guarda o ponto e devolve o gancho na hora
                        _pendingPt = pt;
                        if (!_dragPending)
                        {
                            _dragPending = true;
                            try { _sync.BeginInvoke(new Action(DragMove)); } catch { _dragPending = false; }
                        }
                    }
                    else if (msg == 0x0202 && _dragging)
                    {
                        _dragging = false;
                        _pendingPt = pt;
                        try { _sync.BeginInvoke(new Action(DragUp)); } catch { }
                    }
                }
            }
            catch (Exception ex) { Log("mouse err " + ex.Message); }
            finally
            {
                int dt = unchecked(Environment.TickCount - tHook);
                if (dt > 25) Log("hook lento " + dt + "ms");
            }
            return Win32.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void DragMove()
        {
            _dragPending = false;
            try
            {
                if (!_dragging) return;
                Point pt = _pendingPt;
                if (_overlay == null)
                {
                    Rectangle cur = Win32.Rect(_dragWnd);
                    bool movedWin = Math.Abs(cur.X - _dragRect.X) > 4 || Math.Abs(cur.Y - _dragRect.Y) > 4;
                    if (movedWin)
                    {
                        int t0 = Environment.TickCount;
                        _initialHover = pt;
                        ShowOverlay(Overlay.ModeDrag);
                        if (_overlay != null && _overlay.InitialHover.IsEmpty) _overlay.SetHover(pt);
                        _lastHover = DateTime.Now;
                        int dtOver = unchecked(Environment.TickCount - t0);
                        if (dtOver > 80) Log("overlay drag " + dtOver + "ms");
                    }
                }
                if (_overlay != null)
                {
                    // so' calcula a zona aqui (barato): a pintura e' do timer da zona ativa
                    if (pt != _lastHoverPt) { _lastHover = DateTime.Now; _lastHoverPt = pt; }
                    _overlay.SetHover(pt);
                }
                // a zona ativa cresce a partir da janela: o desenho vai para a fila
                _hotPt = pt;
                if (!_hotPending)
                {
                    _hotPending = true;
                    try { _sync.BeginInvoke(new Action(HotTick)); } catch { _hotPending = false; }
                }
            }
            catch (Exception ex) { Log("drag move err " + ex.Message); }
        }

        /// <summary>Zona ativa do arraste: mostra a zona sob o cursor crescendo a partir do
        /// canto mais proximo da janela arrastada, anima em alguns quadros e repinta.</summary>
        private void HotTick()
        {
            _hotPending = false;
            try
            {
                if (!_dragging || _overlay == null || !_overlay.DragMode) { _hotTimer.Stop(); return; }
                Point pt = _hotPt;
                _overlay.SetHover(pt);
                Mon hm; Rectangle hz;
                _hotNoZone = !_overlay.Hovered(out hm, out hz);
                if (!_hotNoZone)
                {
                    Rectangle from = _overlay.DragWin;
                    if (from.IsEmpty) from = new Rectangle(pt.X, pt.Y, 1, 1);
                    int cx = from.Left + from.Width / 2, cy = from.Top + from.Height / 2;
                    int corner = (pt.X >= cx ? 1 : 0) + (pt.Y >= cy ? 2 : 0);
                    _overlay.ShowHot(hz, corner);
                    if (!_hotTimer.Enabled) _hotTimer.Start();
                }
                else
                {
                    _overlay.HideHot();
                    _hotTimer.Stop();
                }
            }
            catch (Exception ex) { Log("hot err " + ex.Message); _hotTimer.Stop(); }
        }

        private void HotAnimTick()
        {
            try
            {
                if (_overlay == null || !_overlay.DragMode) { _hotTimer.Stop(); return; }
                if (_hotNoZone) { _hotTimer.Stop(); return; }
                if (!_overlay.StepHot()) _hotTimer.Stop();
            }
            catch (Exception ex) { Log("hot anim err " + ex.Message); _hotTimer.Stop(); }
        }

        private void DragUp()
        {
            try
            {
                Point pt = _pendingPt;
                if (_overlay != null)
                {
                    _overlay.SetHover(pt);
                    Mon pm; Rectangle pr;
                    if (_overlay.Hovered(out pm, out pr))
                    {
                        _pendingTarget = _dragWnd;
                        _pendingMon = pm;
                        _pendingRect = pr;
                        _snapTimer.Start();
                    }
                    _overlay.Close();
                    _overlay = null;
                }
                CloseBase();
                _dragWnd = IntPtr.Zero;
            }
            catch (Exception ex) { Log("drag up err " + ex.Message); }
            finally { try { _hotTimer.Stop(); } catch { } }
        }

        private void MoveStart(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            try { if (idObject == 0) _movingHwnd = hwnd; }
            catch { }
        }

        private void Quit()
        {
            Log("saindo pelo menu da bandeja");
            try { if (_mouseHook != IntPtr.Zero) Win32.UnhookWindowsHookEx(_mouseHook); } catch { }
            try { if (_moveHook != IntPtr.Zero) Win32.UnhookWinEvent(_moveHook); } catch { }
            try { if (_moveStartHook != IntPtr.Zero) Win32.UnhookWinEvent(_moveStartHook); } catch { }
            try { _sync.Dispose(); } catch { }
            try
            {
                for (int i = 1; i <= 12; i++) Win32.UnregisterHotKey(_msg.Handle, i);
            }
            catch { }
            try { _tray.Visible = false; Thread.Sleep(120); _tray.Dispose(); } catch { }
            try { Application.Exit(); } catch { }
            ExitThread();
        }
    }

    internal static class Program
    {
        [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

        /// <summary>Rodando fora da pasta instalada: guarda os dados ao lado do exe (pendrive, pasta
        /// portatil) em vez de %LOCALAPPDATA%. Nada a configurar: basta copiar o exe.</summary>
        public static readonly bool Portable = DetectPortable();

        private static bool DetectPortable()
        {
            try
            {
                string here = Path.GetFullPath(Path.GetDirectoryName(Application.ExecutablePath)).TrimEnd('\\');
                string inst = Path.GetFullPath(InstalledDir).TrimEnd('\\');
                return !string.Equals(here, inst, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static string InstalledDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SnoopWinZones"); }
        }

        /// <summary>Mensagem registrada usada para acordar a instancia que ja esta rodando.</summary>
        public static uint ShowMessage
        {
            get { try { return RegisterWindowMessage("SnoopWinZones_Show" + (Portable ? "_P" : "")); } catch { return 0; } }
        }

        /// <summary>Abrir o exe de novo traz a janela de configuracao da instancia atual.</summary>
        private static void SignalRunning()
        {
            try { PostMessage(new IntPtr(0xFFFF), ShowMessage, IntPtr.Zero, IntPtr.Zero); } catch { }
        }

        private static string _dataDir;

        public static string DataDir
        {
            get
            {
                if (_dataDir != null) return _dataDir;
                string inst = InstalledDir;
                if (!Portable) return _dataDir = inst;
                string dir = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "dados");
                try
                {
                    Directory.CreateDirectory(dir);
                    string probe = Path.Combine(dir, ".escrita");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    return _dataDir = dir;
                }
                catch
                {
                    // pasta sem permissao de escrita (pendrive protegido): volta para o padrao
                    return _dataDir = inst;
                }
            }
        }

        public static void Log(string s)
        {
            try
            {
                string d = DataDir;
                Directory.CreateDirectory(d);
                File.AppendAllText(Path.Combine(d, "app.log"), DateTime.Now.ToString("dd/MM HH:mm:ss") + "  " + s + System.Environment.NewLine);
            }
            catch { }
        }

        /// <summary>Verdadeiro quando a instancia instalada (ou de outra pasta) esta com o mutex.</summary>
        private static bool OtherInstanceRunning()
        {
            try
            {
                Mutex other;
                if (!Mutex.TryOpenExisting("SnoopWinZones_SingleInstance", out other)) return false;
                other.Dispose();
                return true;
            }
            catch { return false; }
        }

        [STAThread]
        private static void Main()
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log("FATAL " + e.ExceptionObject); };
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { Log("THREAD " + e.Exception); };
            bool created;
            Mutex mutex = new Mutex(true, "SnoopWinZones_SingleInstance" + (Portable ? "_P" : ""), out created);
            if (!created) { SignalRunning(); return; }
            // portatil rodando com a versao instalada aberta: as duas mexem nas mesmas janelas
            if (Portable && OtherInstanceRunning())
            {
                Log("portatil recusou abrir: a versao instalada esta rodando");
                MessageBox.Show("O Snoop WinZones instalado já está rodando.\n\nFeche-o (janela de configuração, botão Fechar) antes de abrir a versão portátil — as duas tentam encaixar as mesmas janelas.",
                    "Snoop WinZones", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { SetProcessDPIAware(); } catch { }
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
            try { ServicePointManager.Expect100Continue = false; } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Log("start" + (Portable ? " (portatil, dados em " + DataDir + ")" : ""));
            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(delegate(object s, UnhandledExceptionEventArgs e) { Log("CRASH " + e.ExceptionObject); });
            try
            {
                App a = new App();
                Log("ctor ok");
                Application.Run(a);
            }
            catch (Exception ex) { Log("FATAL " + ex); }
            GC.KeepAlive(mutex);
        }
    }
}
