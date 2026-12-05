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
        public const string Version = "1.0.0";
        public const string Author = "xSnoopx";
        public const string Repo = "xsnoopx/SnoopWinZones";
        public const string Site = "https://snoop-apps.pages.dev/";
        public const string UpdatesUrl = "https://snoop-apps.pages.dev/updates.json";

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
        private bool _hover, _down;

        public SNButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 9.5f);
            ForeColor = Brand.Text;
            Height = 38;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill;
            Color border;
            Color text = ForeColor;
            if (Accent)
            {
                fill = _down ? Color.FromArgb(104, 30, 208) : (_hover ? Color.FromArgb(148, 66, 255) : Brand.Accent);
                border = Color.FromArgb(90, Brand.AccentLight);
            }
            else if (Ghost)
            {
                fill = _down ? Color.FromArgb(40, 31, 58) : (_hover ? Color.FromArgb(34, 26, 50) : Brand.Bg);
                border = _hover ? Color.FromArgb(120, Brand.AccentLight) : Brand.Line;
            }
            else
            {
                fill = _down ? Color.FromArgb(40, 32, 58) : (_hover ? Color.FromArgb(46, 37, 66) : Brand.CardSoft);
                border = _hover ? Color.FromArgb(110, Brand.AccentLight) : Brand.Line;
            }
            Draw.FillRound(g, r, 10, fill);
            Draw.StrokeRound(g, r, 10, border);
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleCenter))
                Draw.Text(g, Text, Font, Enabled ? text : Brand.Muted, new Rectangle(6, 0, Width - 12, Height), sf);
        }
    }

    internal class SNCombo : Control
    {
        private readonly List<string> _items = new List<string>();
        private int _index = -1;
        private bool _hover;
        public event EventHandler SelectedIndexChanged;
        public event Action Dropped;

        public SNCombo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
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
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Draw.FillRound(g, r, 9, Brand.Bg);
            Draw.StrokeRound(g, r, 9, _hover ? Color.FromArgb(120, Brand.AccentLight) : Brand.Line);
            string txt = SelectedItem == null ? "" : SelectedItem;
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, txt, Font, Brand.Text, new Rectangle(12, 0, Width - 40, Height), sf);
            Point c = new Point(Width - 18, Height / 2);
            using (Pen p = new Pen(Brand.Muted, 1.6f))
            {
                g.DrawLine(p, c.X - 4, c.Y - 2, c.X, c.Y + 2);
                g.DrawLine(p, c.X, c.Y + 2, c.X + 4, c.Y - 2);
            }
        }
    }

    internal class SNNum : Control
    {
        private int _value = 3;
        private int _min = 1, _max = 99;
        private bool _hover, _plusHover, _minusHover;
        public event EventHandler ValueChanged;

        public SNNum()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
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
            bool plus = e.X > Width - 30;
            bool minus = e.X < 30;
            if (plus != _plusHover || minus != _minusHover) { _plusHover = plus; _minusHover = minus; Invalidate(); }
            Cursor = (plus || minus) ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hover = false; _plusHover = _minusHover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.X > Width - 30) Value = _value + 1;
            else if (e.X < 30) Value = _value - 1;
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e) { Value = _value + (e.Delta > 0 ? 1 : -1); base.OnMouseWheel(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Draw.FillRound(g, r, 9, Brand.Bg);
            Draw.StrokeRound(g, r, 9, _hover ? Color.FromArgb(120, Brand.AccentLight) : Brand.Line);
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleCenter))
                Draw.Text(g, _value.ToString(), Font, Brand.Text, new Rectangle(30, 0, Width - 60, Height), sf);
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleCenter))
            {
                Draw.Text(g, "\u2212", Font, _minusHover ? Brand.AccentLight : Brand.Muted, new Rectangle(0, 0, 30, Height), sf);
                Draw.Text(g, "+", Font, _plusHover ? Brand.AccentLight : Brand.Muted, new Rectangle(Width - 30, 0, 30, Height), sf);
            }
        }
    }

    internal class SNCheck : Control
    {
        private bool _checked;
        private bool _hover;
        public event EventHandler CheckedChanged;

        public SNCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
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
            int w = 42, h = 22;
            Rectangle track = new Rectangle(0, (Height - h) / 2, w, h);
            Color fill = _checked ? Brand.Accent : Color.FromArgb(46, 37, 62);
            if (_hover) fill = _checked ? Color.FromArgb(148, 66, 255) : Color.FromArgb(58, 47, 78);
            Draw.FillRound(g, track, h / 2, fill);
            Draw.StrokeRound(g, track, h / 2, _checked ? Color.FromArgb(120, Brand.AccentLight) : Brand.Line);
            int knob = h - 6;
            int kx = _checked ? track.Right - knob - 3 : track.X + 3;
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
                int x = area.X + (int)((long)n.X * area.Width / MULT);
                int y = area.Y + (int)((long)n.Y * area.Height / MULT);
                int w = (int)((long)n.Width * area.Width / MULT);
                int h = (int)((long)n.Height * area.Height / MULT);
                if (w > 8 && h > 8) zones.Add(new Rectangle(x, y, w, h));
            }
            return zones;
        }

        public static Rectangle Normalize(Rectangle area, Rectangle r)
        {
            int x = (int)((long)(r.X - area.X) * MULT / area.Width);
            int y = (int)((long)(r.Y - area.Y) * MULT / area.Height);
            int w = (int)((long)r.Width * MULT / area.Width);
            int h = (int)((long)r.Height * MULT / area.Height);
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

    // ultima posicao conhecida de uma janela (retangulo normalizado 0..10000 no monitor)
    internal class Placement
    {
        public string Exe;
        public string Device;
        public Rectangle R;
    }

    internal class Config
    {
        public Dictionary<string, ZoneSet> Layouts = new Dictionary<string, ZoneSet>();
        public List<Pin> Pins = new List<Pin>();
        public List<Placement> Positions = new List<Placement>();
        public bool RememberPositions = true;
        private string _path;

        public Placement FindPlacement(string exe)
        {
            if (exe == null) return null;
            for (int i = 0; i < Positions.Count; i++)
                if (string.Equals(Positions[i].Exe, exe, StringComparison.OrdinalIgnoreCase)) return Positions[i];
            return null;
        }

        public void RememberPosition(string exe, string device, Rectangle norm)
        {
            if (exe == null || device == null || norm.Width <= 0 || norm.Height <= 0) return;
            Placement p = FindPlacement(exe);
            if (p == null) { p = new Placement(); p.Exe = exe; Positions.Add(p); }
            p.Device = device;
            p.R = norm;
            Save();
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
                        if (pl.R.Width > 0 && pl.R.Height > 0) Positions.Add(pl);
                    }
                    else if (p.Length >= 3 && p[0] == "SETTING" && p[1] == "remember")
                    {
                        RememberPositions = p[2] != "0";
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
                    lines.Add("POS\t" + pl.Device + "\t" + pl.R.X + "\t" + pl.R.Y + "\t" + pl.R.Width + "\t" + pl.R.Height + "\t" + pl.Exe);
                lines.Add("SETTING\tremember\t" + (RememberPositions ? "1" : "0"));
                File.WriteAllLines(_path, lines.ToArray(), Encoding.UTF8);
            }
            catch { }
        }
    }

    internal static class Win32
    {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }

        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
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

        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate bool EnumProc(IntPtr h, IntPtr l);

        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOOWNERZORDER = 0x0200;

        public static Rectangle Rect(IntPtr h)
        {
            RECT r;
            if (!GetWindowRect(h, out r)) return Rectangle.Empty;
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        public static void Snap(IntPtr h, Rectangle z)
        {
            if (h == IntPtr.Zero) return;
            bool zoomed = IsZoomed(h);
            if (zoomed) ShowWindow(h, 9);
            bool ok = SetWindowPos(h, IntPtr.Zero, z.X, z.Y, z.Width, z.Height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            int err = Marshal.GetLastWin32Error();
            Program.Log("  setpos ok=" + ok + " err=" + err + " zoomed=" + zoomed);
        }

        public static string ExeOf(IntPtr hwnd)
        {
            try
            {
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return "";
                IntPtr p = OpenProcess(0x1000, false, pid);
                if (p == IntPtr.Zero) return "";
                try
                {
                    StringBuilder sb = new StringBuilder(1024);
                    int size = sb.Capacity;
                    if (QueryFullProcessImageName(p, 0, sb, ref size)) return Path.GetFileName(sb.ToString());
                    return "";
                }
                finally { CloseHandle(p); }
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
            if (pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id) return false;
            return true;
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
        private int _anchorZone = -1;
        private Mon _anchorMon;
        private readonly List<Rectangle> _zones = new List<Rectangle>();
        private Point _editOrigin;
        private Rectangle _rubber = Rectangle.Empty;
        private bool _editing;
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
                if (_mode == ModeDrag) cp.ExStyle |= 0x20 | 0x08000000;
                return cp;
            }
        }

        public void SetZones(List<Rectangle> zs)
        {
            _zones.Clear();
            _zones.AddRange(zs);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Render();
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
            Mon mm = null;
            int zi = -1;
            Rectangle zr = Rectangle.Empty;
            foreach (Mon m in _mons)
            {
                if (!m.Bounds.Contains(screenPt)) continue;
                List<Rectangle> zs = _cfg.For(m.Device).Compute(m.Bounds);
                for (int i = 0; i < zs.Count; i++)
                {
                    if (zs[i].Contains(screenPt)) { zi = i; zr = zs[i]; break; }
                }
                mm = m;
                break;
            }
            if (_mode == ModeDrag)
            {
                if (zi >= 0)
                {
                    if (_anchorZone < 0 || _anchorMon != mm) { _anchorMon = mm; _anchorZone = zi; }
                    zr = SpanRect(mm, _anchorZone, zi);
                }
                else if (_anchorZone >= 0 && _anchorMon != null)
                {
                    zr = SpanRect(_anchorMon, _anchorZone, _anchorZone);
                    mm = _anchorMon;
                }
                else zr = Rectangle.Empty;
                zi = zr.IsEmpty ? -1 : 0;
            }
            bool changed = zi != _hoverZone || mm != _hoverMon || zr != _hoverRect;
            _hoverZone = zi;
            _hoverMon = mm;
            _hoverRect = zr;
            if (changed) Render();
        }

        private Rectangle SpanRect(Mon m, int a, int b)
        {
            List<Rectangle> zs = _cfg.For(m.Device).Compute(m.Bounds);
            if (a < 0 || a >= zs.Count || b < 0 || b >= zs.Count) return Rectangle.Empty;
            Rectangle bounds = Rectangle.Union(zs[a], zs[b]);
            Rectangle result = Rectangle.Empty;
            for (int i = 0; i < zs.Count; i++)
            {
                if (bounds.Contains(zs[i]))
                    result = result.IsEmpty ? zs[i] : Rectangle.Union(result, zs[i]);
            }
            return result;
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
            if (_mode == ModeEdit)
            {
                Point pt = Clamp(Cursor.Position);
                if (e.Button == MouseButtons.Right)
                {
                    for (int i = _zones.Count - 1; i >= 0; i--)
                    {
                        if (_zones[i].Contains(pt)) { _zones.RemoveAt(i); Render(); return; }
                    }
                    return;
                }
                _editOrigin = pt;
                _rubber = new Rectangle(pt, Size.Empty);
                _editing = true;
                Render();
                return;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_mode == ModeEdit)
            {
                if (!_editing) return;
                Point pt = Clamp(Cursor.Position);
                _rubber = Rectangle.FromLTRB(Math.Min(_editOrigin.X, pt.X), Math.Min(_editOrigin.Y, pt.Y), Math.Max(_editOrigin.X, pt.X), Math.Max(_editOrigin.Y, pt.Y));
                Render();
                return;
            }
            SetHover(Cursor.Position);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_mode != ModeEdit) return;
            if (!_editing) return;
            _editing = false;
            if (_rubber.Width >= 40 && _rubber.Height >= 40) _zones.Add(_rubber);
            _rubber = Rectangle.Empty;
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
            if (_mode == ModeEdit)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    if (Edited != null) Edited(new List<Rectangle>(_zones));
                    Close();
                }
                return;
            }
            int n = (int)e.KeyCode - (int)Keys.D1;
            if (n >= 0 && n <= 8)
            {
                Point c = Cursor.Position;
                foreach (Mon m in _mons)
                {
                    if (!m.Bounds.Contains(c)) continue;
                    List<Rectangle> zs = _cfg.For(m.Device).Compute(m.Bounds);
                    if (n < zs.Count && Picked != null) Picked(m, zs[n]);
                    break;
                }
                Close();
            }
        }

        private void Render()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            if (vs.Width <= 0 || vs.Height <= 0) return;
            try
            {
                using (Bitmap bmp = new Bitmap(vs.Width, vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(_mode == ModeEdit ? Color.FromArgb(110, 0, 0, 0) : Color.FromArgb(130, 0, 0, 0));
                        if (_mode == ModeEdit)
                        {
                            RenderEdit(g, vs);
                        }
                        else
                        {
                            RenderZones(g, vs);
                        }
                    }
                    Push(bmp, vs);
                }
            }
            catch (Exception ex) { Program.Log("render err " + ex.Message); }
        }

        private void RenderZones(Graphics g, Rectangle vs)
        {
            foreach (Mon m in _mons)
            {
                List<Rectangle> zs = _cfg.For(m.Device).Compute(m.Bounds);
                for (int i = 0; i < zs.Count; i++)
                {
                    Rectangle z = zs[i];
                    Rectangle r = new Rectangle(z.X - vs.X, z.Y - vs.Y, z.Width, z.Height);
                    bool hot = m == _hoverMon && !_hoverRect.IsEmpty && _hoverRect.Contains(z);
                    using (SolidBrush b = new SolidBrush(hot ? Color.FromArgb(110, 60, 140, 255) : Color.FromArgb(26, 120, 180, 255)))
                        g.FillRectangle(b, r);
                    using (Pen p = new Pen(hot ? Color.FromArgb(255, 255, 255) : Color.FromArgb(170, 210, 230, 255), hot ? 4f : 2f))
                        g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
                    using (Font f = new Font("Segoe UI", hot ? 26f : 18f, FontStyle.Bold))
                    using (SolidBrush tb = new SolidBrush(hot ? Color.White : Color.FromArgb(190, 255, 255, 255)))
                    {
                        string num = (i + 1).ToString();
                        SizeF sz = g.MeasureString(num, f);
                        g.DrawString(num, f, tb, r.X + (r.Width - sz.Width) / 2f, r.Y + (r.Height - sz.Height) / 2f);
                    }
                }
            }
            if (_hoverMon != null && !_hoverRect.IsEmpty)
            {
                Rectangle ur = new Rectangle(_hoverRect.X - vs.X, _hoverRect.Y - vs.Y, _hoverRect.Width, _hoverRect.Height);
                using (Pen p = new Pen(Color.White, 3f)) g.DrawRectangle(p, ur.X, ur.Y, ur.Width - 1, ur.Height - 1);
            }
        }

        private void RenderEdit(Graphics g, Rectangle vs)
        {
            foreach (Rectangle z in _zones)
            {
                Rectangle r = new Rectangle(z.X - vs.X, z.Y - vs.Y, z.Width, z.Height);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 60, 140, 255))) g.FillRectangle(b, r);
                using (Pen p = new Pen(Color.FromArgb(230, 255, 255, 255), 2f)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
                using (Font f = new Font("Segoe UI", 14f, FontStyle.Bold))
                using (SolidBrush tb = new SolidBrush(Color.White))
                    g.DrawString((_zones.IndexOf(z) + 1).ToString(), f, tb, r.X + 8, r.Y + 6);
            }
            if (!_rubber.IsEmpty)
            {
                Rectangle r = new Rectangle(_rubber.X - vs.X, _rubber.Y - vs.Y, _rubber.Width, _rubber.Height);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 120, 200, 255))) g.FillRectangle(b, r);
                using (Pen p = new Pen(Color.White, 2f)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1); }
            }
            using (Font f = new Font("Segoe UI", 13f))
            using (SolidBrush tb = new SolidBrush(Color.White))
            {
                g.DrawString("Arraste para criar zonas   -   botao direito apaga uma zona   -   ENTER salva   -   ESC cancela", f, tb, 40, 30);
                g.DrawString("zonas: " + _zones.Count, f, tb, 40, 60);
            }
        }

        private void Push(Bitmap bmp, Rectangle vs)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr mem = CreateCompatibleDC(screen);
            IntPtr hbmp = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = SelectObject(mem, hbmp);
            POINT src = new POINT();
            POINT dst = new POINT(); dst.X = vs.X; dst.Y = vs.Y;
            SIZE size = new SIZE(); size.cx = bmp.Width; size.cy = bmp.Height;
            BLENDFUNC bf = new BLENDFUNC(); bf.op = 0; bf.flags = 0; bf.alpha = 255; bf.format = 1;
            UpdateLayeredWindow(Handle, screen, ref dst, ref size, mem, ref src, 0, ref bf, 2);
            SelectObject(mem, old);
            DeleteObject(hbmp);
            DeleteDC(mem);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }
    internal class ConfigForm : Form
    {
        private const int W = 720;
        private const int H = 700;

        private readonly List<Mon> _mons;
        private readonly Config _cfg;
        private readonly Func<Mon, bool> _editZones;
        private readonly Action _checkUpdates;
        private readonly SNCombo _cmbMon;
        private readonly SNCombo _cmbType;
        private readonly SNNum _numN;
        private readonly SNNum _numGap;
        private readonly SNNum _numMargin;
        private readonly SNCheck _chkMemory;
        private readonly Panel _preview;
        private readonly List<Mon> _items = new List<Mon>();
        private string _status = "";

        private static readonly string[] Types = { "prioritygrid", "grid", "cols", "rows", "focus", "mainleft", "mainright", "canvas" };
        private static readonly string[] TypeNames = { "Priority Grid", "Grade", "Colunas", "Linhas", "Foco", "Principal esquerda", "Principal direita", "Canvas (desenhado)" };

        private static readonly Rectangle CardA = new Rectangle(16, 104, W - 32, 148);
        private static readonly Rectangle CardB = new Rectangle(16, 264, W - 32, 252);
        private static readonly Rectangle CardC = new Rectangle(16, 528, W - 32, 100);

        public ConfigForm(List<Mon> mons, Config cfg, Func<Mon, bool> editZones, Action checkUpdates)
        {
            _mons = mons;
            _cfg = cfg;
            _editZones = editZones;
            _checkUpdates = checkUpdates;

            Text = Brand.Name;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            BackColor = Brand.Bg;
            ForeColor = Brand.Text;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            KeyPreview = true;
            ShowInTaskbar = true;
            Icon = Brand.AppIcon();
            try { Region = new Region(Draw.Round(new Rectangle(0, 0, W, H), 16)); } catch { }

            SNButton close = new SNButton();
            close.Text = "\u2715";
            close.Ghost = true;
            close.Bounds = new Rectangle(W - 56, 30, 32, 32);
            close.Click += new EventHandler(delegate(object s, EventArgs e) { Close(); });

            _cmbMon = new SNCombo();
            _cmbMon.Bounds = new Rectangle(110, 138, 290, 36);
            foreach (Mon m in mons)
            {
                _items.Add(m);
                _cmbMon.Items.Add("Monitor " + (_items.Count) + "   \u00b7   " + m.Bounds.Width + " x " + m.Bounds.Height + (m.Primary ? "  (principal)" : ""));
            }
            if (_cmbMon.Items.Count > 0) _cmbMon.SelectedIndex = 0;

            _cmbType = new SNCombo();
            _cmbType.Bounds = new Rectangle(490, 138, 182, 36);
            foreach (string s in TypeNames) _cmbType.Items.Add(s);

            _numN = new SNNum();
            _numN.Bounds = new Rectangle(94, 186, 92, 36);
            _numN.Minimum = 1; _numN.Maximum = 16; _numN.Value = 3;

            _numGap = new SNNum();
            _numGap.Bounds = new Rectangle(262, 186, 92, 36);
            _numGap.Minimum = 0; _numGap.Maximum = 80; _numGap.Value = 16;

            _numMargin = new SNNum();
            _numMargin.Bounds = new Rectangle(430, 186, 92, 36);
            _numMargin.Minimum = 0; _numMargin.Maximum = 80; _numMargin.Value = 0;

            _preview = new Panel();
            _preview.Bounds = new Rectangle(32, 296, W - 64, 204);
            _preview.BackColor = Color.FromArgb(15, 12, 23);
            _preview.Paint += new PaintEventHandler(Preview_Paint);
            _preview.Resize += new EventHandler(delegate(object s, EventArgs e)
            {
                try { _preview.Region = new Region(Draw.Round(new Rectangle(0, 0, _preview.Width, _preview.Height), 10)); }
                catch { }
            });

            _chkMemory = new SNCheck();
            _chkMemory.Bounds = new Rectangle(32, 560, 42, 22);
            _chkMemory.Checked = cfg.RememberPositions;
            _chkMemory.CheckedChanged += new EventHandler(delegate(object s, EventArgs e)
            {
                _cfg.RememberPositions = _chkMemory.Checked;
                _cfg.Save();
                _status = _chkMemory.Checked ? "As janelas vao reabrir onde voce deixou." : "As janelas abrem no lugar padrao do programa.";
                Invalidate();
            });

            SNButton update = new SNButton();
            update.Text = "Verificar atualiza\u00e7\u00f5es";
            update.Bounds = new Rectangle(330, 554, 180, 34);
            update.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                _status = "Procurando versao nova...";
                Invalidate();
                if (_checkUpdates != null) _checkUpdates();
            });

            SNButton forget = new SNButton();
            forget.Text = "Esquecer posi\u00e7\u00f5es";
            forget.Ghost = true;
            forget.Bounds = new Rectangle(518, 554, 168, 34);
            forget.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                _cfg.ForgetAllPositions();
                _status = "Posicoes esquecidas: as janelas voltam a abrir no lugar padrao.";
                Invalidate();
            });

            SNButton edit = new SNButton();
            edit.Text = "Editar zonas";
            edit.Bounds = new Rectangle(32, 644, 150, 38);
            edit.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                Mon m = SelectedMon();
                if (m == null || _editZones == null) return;
                if (_editZones(m)) { LoadSelected(); _preview.Invalidate(); }
            });

            SNButton save = new SNButton();
            save.Text = "Salvar";
            save.Accent = true;
            save.Bounds = new Rectangle(438, 644, 110, 38);
            save.Click += new EventHandler(Save_Click);

            SNButton closeBtn = new SNButton();
            closeBtn.Text = "Fechar";
            closeBtn.Ghost = true;
            closeBtn.Bounds = new Rectangle(556, 644, 116, 38);
            closeBtn.Click += new EventHandler(delegate(object s, EventArgs e) { Close(); });

            Controls.Add(close);
            Controls.Add(_cmbMon);
            Controls.Add(_cmbType);
            Controls.Add(_numN);
            Controls.Add(_numGap);
            Controls.Add(_numMargin);
            Controls.Add(_preview);
            Controls.Add(_chkMemory);
            Controls.Add(update);
            Controls.Add(forget);
            Controls.Add(edit);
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
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1)
                {
                    Point p = PointToClient(new Point(Cursor.Position.X, Cursor.Position.Y));
                    if (p.Y < 96) m.Result = (IntPtr)2;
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
            _preview.Invalidate();
        }

        private void Preview_Paint(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(15, 12, 23));
            Mon m = SelectedMon();
            if (m == null) return;
            ZoneSet z = Current();
            Rectangle target = new Rectangle(14, 14, _preview.Width - 28, _preview.Height - 28);
            float sc = Math.Min((float)target.Width / m.Bounds.Width, (float)target.Height / m.Bounds.Height);
            int w = (int)(m.Bounds.Width * sc), h = (int)(m.Bounds.Height * sc);
            Rectangle screen = new Rectangle(target.X + (target.Width - w) / 2, target.Y + (target.Height - h) / 2, w, h);

            Draw.FillRound(g, new Rectangle(screen.X - 6, screen.Y - 6, screen.Width + 12, screen.Height + 12), 12, Color.FromArgb(26, 20, 40));
            Draw.FillRound(g, screen, 6, Color.FromArgb(20, 16, 30));

            List<Rectangle> zs = z.Compute(m.Bounds);
            for (int i = 0; i < zs.Count; i++)
            {
                Rectangle r = zs[i];
                Rectangle rr = new Rectangle(screen.X + (int)(r.X * sc), screen.Y + (int)(r.Y * sc), Math.Max(2, (int)(r.Width * sc)), Math.Max(2, (int)(r.Height * sc)));
                Draw.FillRound(g, rr, 5, Color.FromArgb(86, 40, 78), Color.FromArgb(46, 26, 120), 90f);
                Draw.StrokeRound(g, rr, 5, Color.FromArgb(150, Brand.Cyan));
                int d = 22;
                Rectangle chip = new Rectangle(rr.X + 6, rr.Y + 6, d, d);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(230, Brand.Accent))) g.FillEllipse(b, chip);
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleCenter))
                using (Font f2 = new Font("Segoe UI Semibold", 8.5f))
                    Draw.Text(g, (i + 1).ToString(), f2, Color.White, chip, sf);
            }

            Draw.StrokeRound(g, screen, 6, Color.FromArgb(120, Brand.Line));
        }

        private void Save_Click(object s, EventArgs e)
        {
            Mon m = SelectedMon();
            if (m == null) return;
            _cfg.Set(m.Device, Current());
            _status = "Layout salvo para " + m.Device + ".";
            _preview.Invalidate();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, W, H), Brand.BgTop, Brand.Bg, 90f))
                g.FillRectangle(bg, 0, 0, W, H);
            using (LinearGradientBrush glow = new LinearGradientBrush(new Rectangle(0, 0, W, 240), Color.FromArgb(70, Brand.Accent), Color.FromArgb(0, Brand.Accent), 90f))
                g.FillRectangle(glow, 0, 0, W, 240);

            Image logo = Brand.Logo();
            Rectangle lr = new Rectangle(24, 22, 58, 58);
            if (logo != null)
            {
                using (GraphicsPath p = Draw.Round(lr, 14))
                {
                    g.SetClip(p);
                    g.DrawImage(logo, lr);
                    g.ResetClip();
                }
                Draw.StrokeRound(g, lr, 14, Color.FromArgb(110, Brand.AccentLight));
            }

            using (Font ft = new Font("Segoe UI Semibold", 16f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
            {
                int wSnoop = (int)g.MeasureString("Snoop ", ft).Width - 4;
                Draw.Text(g, "Snoop ", ft, Brand.Text, new Rectangle(96, 20, wSnoop + 6, 32), sf);
                Draw.Text(g, "WinZones", ft, Brand.AccentLight, new Rectangle(96 + wSnoop, 20, 240, 32), sf);
            }
            using (Font fs = new Font("Segoe UI", 8.5f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, "Snoop App's  \u00b7  zonas de encaixe  \u00b7  v" + Brand.Version, fs, Brand.Muted, new Rectangle(96, 50, 420, 20), sf);

            Card(g, CardA, "MONITOR E LAYOUT");
            Card(g, CardB, "PR\u00c9VIA");
            Card(g, CardC, "OP\u00c7\u00d5ES");

            using (Font fl = new Font("Segoe UI", 8.5f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
            {
                Draw.Text(g, "Monitor", fl, Brand.Muted, new Rectangle(32, 146, 80, 20), sf);
                Draw.Text(g, "Layout", fl, Brand.Muted, new Rectangle(424, 146, 60, 20), sf);
                Draw.Text(g, "Zonas", fl, Brand.Muted, new Rectangle(32, 194, 60, 20), sf);
                Draw.Text(g, "Espa\u00e7o", fl, Brand.Muted, new Rectangle(200, 194, 60, 20), sf);
                Draw.Text(g, "Borda", fl, Brand.Muted, new Rectangle(368, 194, 58, 20), sf);
                Draw.Text(g, "Lembrar onde a janela foi arrastada", fl, Brand.Text, new Rectangle(84, 559, 240, 24), sf);
            }

            using (Font fs = new Font("Segoe UI", 8f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
            {
                Draw.Text(g, _cfg.Positions.Count + " posi\u00e7\u00e3o(\u00f5es) lembrada(s)", fs, Brand.Muted, new Rectangle(32, 598, 290, 20), sf);
                if (_status.Length > 0)
                    Draw.Text(g, _status, fs, Brand.AccentLight, new Rectangle(330, 598, 358, 20), sf);
            }


            using (Pen p = new Pen(Color.FromArgb(60, Brand.Line), 1f)) g.DrawLine(p, 16, 96, W - 16, 96);
        }

        private void Card(Graphics g, Rectangle r, string title)
        {
            Draw.FillRound(g, r, 14, Color.FromArgb(238, Brand.Card));
            Draw.StrokeRound(g, r, 14, Brand.Line);
            using (SolidBrush b = new SolidBrush(Brand.CardSoft)) g.FillRectangle(b, r.X + 20, r.Y + 18, 3, 12);
            using (Font ft = new Font("Segoe UI Semibold", 7.5f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, title, ft, Brand.AccentLight, new Rectangle(r.X + 30, r.Y + 12, 300, 18), sf);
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

        public UpdateForm()
        {
            Text = "Atualizacao - " + Brand.Name;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(470, 268);
            BackColor = Brand.Bg;
            ForeColor = Brand.Text;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            TopMost = true;
            ShowInTaskbar = false;
            try { Region = new Region(Draw.Round(new Rectangle(0, 0, 470, 268), 16)); } catch { }

            _btnLater = new SNButton();
            _btnLater.Text = "Depois";
            _btnLater.Ghost = true;
            _btnLater.Bounds = new Rectangle(196, 210, 110, 38);
            _btnLater.Click += new EventHandler(delegate(object s, EventArgs e) { Close(); });

            _btnGo = new SNButton();
            _btnGo.Text = "Atualizar agora";
            _btnGo.Accent = true;
            _btnGo.Bounds = new Rectangle(316, 210, 134, 38);
            _btnGo.Click += new EventHandler(delegate(object s, EventArgs e) { StartDownload(); });

            Controls.Add(_btnLater);
            Controls.Add(_btnGo);

            _tick = new System.Windows.Forms.Timer();
            _tick.Interval = 250;
            _tick.Tick += new EventHandler(delegate(object s, EventArgs e) { Tick(); });
            _tick.Start();
        }

        private void StartDownload()
        {
            _started = true;
            _btnGo.Enabled = false;
            _btnLater.Enabled = false;
            _msg = "Baixando a versao " + Updater.Latest + "...";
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
                    _msg = "Nao foi possivel baixar agora. Tente mais tarde.";
                    _btnGo.Enabled = true;
                    _btnLater.Enabled = true;
                    _btnGo.Text = "Tentar de novo";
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
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Brand.BgTop, Brand.Bg, 90f))
                g.FillRectangle(bg, 0, 0, Width, Height);
            Draw.FillRound(g, new Rectangle(12, 12, Width - 24, Height - 24), 14, Color.FromArgb(240, Brand.Card));
            Draw.StrokeRound(g, new Rectangle(12, 12, Width - 24, Height - 24), 14, Brand.Line);

            Image logo = Brand.Logo();
            Rectangle lr = new Rectangle(30, 30, 46, 46);
            if (logo != null)
            {
                using (GraphicsPath p = Draw.Round(lr, 12)) { g.SetClip(p); g.DrawImage(logo, lr); g.ResetClip(); }
                Draw.StrokeRound(g, lr, 12, Color.FromArgb(120, Brand.AccentLight));
            }

            using (Font ft = new Font("Segoe UI Semibold", 12.5f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, "Atualizacao disponivel", ft, Brand.Text, new Rectangle(88, 28, 340, 26), sf);
            using (Font fs = new Font("Segoe UI", 9f))
            using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                Draw.Text(g, "versao " + Brand.Version + "  \u2192  " + Updater.Latest, fs, Brand.AccentLight, new Rectangle(88, 54, 340, 22), sf);

            using (Font fs = new Font("Segoe UI", 8.5f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Near;
                sf.Trimming = StringTrimming.EllipsisWord;
                string notes = Updater.Notes;
                if (notes == null || notes.Length == 0) notes = "Melhorias e correcoes do Snoop WinZones.";
                if (notes.Length > 240) notes = notes.Substring(0, 240) + "...";
                Draw.Text(g, notes, fs, Brand.Muted, new Rectangle(30, 92, Width - 60, 74), sf);
            }

            if (_started)
            {
                Rectangle bar = new Rectangle(30, 174, Width - 60, 8);
                Draw.FillRound(g, bar, 4, Color.FromArgb(40, 32, 58));
                int w = (Width - 60) * Math.Max(0, Math.Min(100, Updater.Progress)) / 100;
                if (w > 2) Draw.FillRound(g, new Rectangle(bar.X, bar.Y, w, bar.Height), 4, Brand.Accent);
                using (Font fs = new Font("Segoe UI", 8f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, Updater.Progress + "%", fs, Brand.Muted, new Rectangle(30, 184, 200, 18), sf);
            }
            else if (_msg.Length > 0)
            {
                using (Font fs = new Font("Segoe UI", 8f))
                using (StringFormat sf = Draw.Align(ContentAlignment.MiddleLeft))
                    Draw.Text(g, _msg, fs, Brand.Red, new Rectangle(30, 176, Width - 60, 20), sf);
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
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && HotKey != null) HotKey(m.WParam.ToInt32());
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
        private DateTime _placedReset = DateTime.Now;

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
            _mons = Monitors.All();

            _msg = new MsgWindow();
            _msg.HotKey += new Action<int>(OnHotKey);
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

            Log("versao " + Brand.Version + " em " + Application.ExecutablePath);

            _tray = new NotifyIcon();
            _tray.Icon = Brand.AppIcon();
            _tray.Text = Brand.Name + " (Ctrl+Alt+Z)";
            _tray.Visible = true;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.BackColor = Brand.Card;
            menu.ForeColor = Brand.Text;
            menu.RenderMode = ToolStripRenderMode.System;
            menu.Font = new Font("Segoe UI", 9f);
            menu.Items.Add("Mostrar zonas (Ctrl+Alt+Z)", null, new EventHandler(delegate(object s, EventArgs e) { ShowOverlay(Overlay.ModePick); }));
            menu.Items.Add("Configurar layout (Ctrl+Alt+C)", null, new EventHandler(delegate(object s, EventArgs e) { OpenConfig(); }));
            menu.Items.Add("Reaplicar janelas fixadas (Ctrl+Alt+R)", null, new EventHandler(delegate(object s, EventArgs e) { ReapplyAll(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Verificar atualiza\u00e7\u00f5es", null, new EventHandler(delegate(object s, EventArgs e) { CheckUpdatesNow(); }));
            menu.Items.Add("Sobre o " + Brand.Name, null, new EventHandler(delegate(object s, EventArgs e) { About(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Sair", null, new EventHandler(delegate(object s, EventArgs e) { Quit(); }));
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += new EventHandler(delegate(object s, EventArgs e) { ShowOverlay(Overlay.ModePick); });

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 900;
            _timer.Tick += new EventHandler(delegate(object s, EventArgs e)
            {
                _ticks++;
                try { CheckNewWindows(); } catch (Exception ex) { Log("pins err " + ex.Message); }
                try { RestorePlacements(); } catch (Exception ex2) { Log("restore err " + ex2.Message); }
                HandleUpdates();
            });
            _timer.Start();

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
                _mons = Monitors.All();
                bool dragMode = mode == Overlay.ModeDrag;
                _targetWnd = Win32.GetForegroundWindow();
                if (!dragMode && !Win32.IsCandidate(_targetWnd)) _targetWnd = IntPtr.Zero;
                Overlay o = new Overlay(_mons, _cfg, mode);
                o.Picked += new Action<Mon, Rectangle>(delegate(Mon m, Rectangle rect)
                {
                    IntPtr target = dragMode ? _dragWnd : _targetWnd;
                    if (target == IntPtr.Zero) return;
                    SnapRect(target, rect);
                });
                o.FormClosed += new FormClosedEventHandler(delegate(object s, FormClosedEventArgs e) { if (ReferenceEquals(_overlay, o)) _overlay = null; });
                _overlay = o;
                o.Show();
                if (!dragMode) { o.Activate(); o.SetHover(Cursor.Position); }
            }
            catch (Exception ex) { Log("overlay err " + ex); }
        }

        private void SnapActiveToZone(int zone)
        {
            _mons = Monitors.All();
            IntPtr h = Win32.GetForegroundWindow();
            Log("snap zone=" + zone + " fg=" + h + " cand=" + Win32.IsCandidate(h));
            if (!Win32.IsCandidate(h)) return;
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
            Win32.Snap(h, r);
            RecordPlacement(h);
        }

        private void MoveEnd(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            try
            {
                if (idObject != 0 || hwnd == IntPtr.Zero) return;
                if (!Win32.IsCandidate(hwnd)) return;
                RecordPlacement(hwnd);
            }
            catch (Exception ex) { Log("move end err " + ex.Message); }
        }

        private void RecordPlacement(IntPtr h)
        {
            if (h == IntPtr.Zero || !_cfg.RememberPositions) return;
            if (Win32.IsZoomed(h) || Win32.IsIconic(h)) return;
            string exe = Win32.ExeOf(h);
            if (exe.Length == 0) return;
            Mon m = Monitors.FromWindow(_mons, h);
            if (m == null) return;
            Rectangle r = Win32.Rect(h);
            if (r.Width < 120 || r.Height < 80) return;
            _cfg.RememberPosition(exe, m.Device, Layouts.Normalize(m.Bounds, r));
        }

        private void RestorePlacements()
        {
            if (!_cfg.RememberPositions || _cfg.Positions.Count == 0) return;
            if ((DateTime.Now - _placedReset).TotalMinutes > 5) { _placed.Clear(); _placedReset = DateTime.Now; }
            Win32.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Win32.IsCandidate(h)) return true;
                if (_placed.Contains(h)) return true;
                if (Win32.IsZoomed(h) || Win32.IsIconic(h)) return true;
                _placed.Add(h);
                string exe = Win32.ExeOf(h);
                if (exe.Length == 0) return true;
                Placement p = _cfg.FindPlacement(exe);
                if (p == null) return true;
                Mon m = null;
                foreach (Mon mm in _mons) if (mm.Device == p.Device) { m = mm; break; }
                if (m == null) return true;
                List<Rectangle> one = new List<Rectangle>();
                one.Add(p.R);
                Rectangle target = Layouts.Canvas(m.Bounds, one)[0];
                Rectangle cur = Win32.Rect(h);
                if (Math.Abs(cur.X - target.X) < 3 && Math.Abs(cur.Y - target.Y) < 3 && Math.Abs(cur.Width - target.Width) < 3) return true;
                Log("restore " + exe + " -> " + target);
                Win32.Snap(h, target);
                return true;
            }, IntPtr.Zero);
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
                _tray.ShowBalloonTip(3000, Brand.Name, "Voce ja esta na versao mais recente (v" + Brand.Version + ").", ToolTipIcon.Info);
            }
        }

        private void About()
        {
            string text = Brand.Name + "  v" + Brand.Version + "\n\n" +
                "Zonas de encaixe para Windows, no estilo do Snoop App's.\n" +
                "Ctrl+Alt+Z mostra as zonas - Ctrl+Alt+1-9 encaixa - Shift+arrastar encaixa com o mouse.\n\n" +
                "Algoritmos de layout portados do FancyZones (PowerToys, Microsoft - MIT).\n" +
                Brand.Site;
            MessageBox.Show(text, "Sobre o " + Brand.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenConfig()
        {
            try
            {
                _mons = Monitors.All();
                ConfigForm f = new ConfigForm(_mons, _cfg, new Func<Mon, bool>(OpenCanvasEditor), new Action(CheckUpdatesNow));
                f.Show();
                f.Activate();
            }
            catch (Exception ex) { Log("config err " + ex.Message); }
        }

        private bool OpenCanvasEditor(Mon m)
        {
            if (m == null) return false;
            try
            {
                Overlay o = new Overlay(_mons, _cfg, Overlay.ModeEdit);
                o.EditBounds = m.Bounds;
                ZoneSet zs = _cfg.For(m.Device);
                List<Rectangle> seed = new List<Rectangle>();
                if (zs.Type == "canvas" && zs.Canvas.Count > 0) seed.AddRange(Layouts.Canvas(m.Bounds, zs.Canvas));
                o.SetZones(seed);
                o.Edited += new Action<List<Rectangle>>(delegate(List<Rectangle> edited)
                {
                    ZoneSet nz = new ZoneSet();
                    nz.Type = "canvas";
                    nz.Gap = zs.Gap;
                    nz.Margin = 0;
                    foreach (Rectangle r in edited) nz.Canvas.Add(Layouts.Normalize(m.Bounds, r));
                    nz.N = nz.Canvas.Count < 1 ? 1 : nz.Canvas.Count;
                    _cfg.Set(m.Device, nz);
                    Log("canvas saved zones=" + nz.Canvas.Count + " device=" + m.Device);
                    if (_tray != null) _tray.ShowBalloonTip(2000, "Zonas", nz.Canvas.Count + " zonas salvas", ToolTipIcon.Info);
                });
                o.Show();
                o.Activate();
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
                _tray.ShowBalloonTip(2000, "Zonas", exe + " desafixado", ToolTipIcon.Info);
                return;
            }
            _cfg.PinExe(exe, m.Device, zone);
            _tray.ShowBalloonTip(2000, "Zonas", exe + " fixado na zona " + (zone + 1), ToolTipIcon.Info);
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
            try
            {
                if (nCode >= 0)
                {
                    int msg = wParam.ToInt32();
                    Point pt = new Point(Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4));
                    if (msg == 0x0201)
                    {
                        bool shift = (Win32.GetAsyncKeyState(0x10) & 0x8000) != 0;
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
                        if (_overlay == null)
                        {
                            Rectangle cur = Win32.Rect(_dragWnd);
                            bool movedWin = Math.Abs(cur.X - _dragRect.X) > 4 || Math.Abs(cur.Y - _dragRect.Y) > 4;
                            if (movedWin)
                            {
                                ShowOverlay(Overlay.ModeDrag);
                                if (_overlay != null) _overlay.SetHover(pt);
                                _lastHover = DateTime.Now;
                            }
                        }
                        else
                        {
                            if ((DateTime.Now - _lastHover).TotalMilliseconds > 40)
                            {
                                _lastHover = DateTime.Now;
                                _overlay.SetHover(pt);
                            }
                        }
                    }
                    else if (msg == 0x0202 && _dragging)
                    {
                        _dragging = false;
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
                        _dragWnd = IntPtr.Zero;
                    }
                }
            }
            catch (Exception ex) { Log("mouse err " + ex.Message); }
            return Win32.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void Quit()
        {
            try { if (_mouseHook != IntPtr.Zero) Win32.UnhookWindowsHookEx(_mouseHook); } catch { }
            try { if (_moveHook != IntPtr.Zero) Win32.UnhookWinEvent(_moveHook); } catch { }
            try
            {
                for (int i = 1; i <= 12; i++) Win32.UnregisterHotKey(_msg.Handle, i);
            }
            catch { }
            _tray.Visible = false;
            _tray.Dispose();
            ExitThread();
        }
    }

    internal static class Program
    {
        [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();

        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SnoopWinZones"); }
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

        [STAThread]
        private static void Main()
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log("FATAL " + e.ExceptionObject); };
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { Log("THREAD " + e.Exception); };
            bool created;
            Mutex mutex = new Mutex(true, "SnoopWinZones_SingleInstance", out created);
            if (!created) return;
            try { SetProcessDPIAware(); } catch { }
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
            try { ServicePointManager.Expect100Continue = false; } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Log("start");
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