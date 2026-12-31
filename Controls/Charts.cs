using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using VisionDoctor.Models;
using VisionDoctor.Services;

namespace VisionDoctor.Controls
{
    /// <summary>
    /// Color tokens and drawing helpers matching preview/vision-doctor-preview.html
    /// in both Light and Dark themes.
    /// </summary>
    public static class Palette
    {
        public static bool IsDark = false;

        public static Color Bg { get { return IsDark ? C("#0D1017") : C("#F2F4F8"); } }
        public static Color Panel { get { return IsDark ? C("#151923") : C("#FFFFFF"); } }
        public static Color PanelSub { get { return IsDark ? C("#1B2130") : C("#F8FAFC"); } }
        public static Color Text { get { return IsDark ? C("#F1F5F9") : C("#111827"); } }
        public static Color Ink2 { get { return IsDark ? C("#CBD5E1") : C("#334155"); } }
        public static Color Muted { get { return IsDark ? C("#8B95A8") : C("#64748B"); } }
        public static Color Line { get { return IsDark ? C("#242C3D") : C("#E2E8F0"); } }
        public static Color LineStrong { get { return IsDark ? C("#333E54") : C("#CBD5E1"); } }
        public static Color Accent { get { return IsDark ? C("#3B82F6") : C("#2563EB"); } }
        public static Color Red { get { return IsDark ? C("#F87171") : C("#DC2626"); } }
        public static Color Green { get { return IsDark ? C("#22C55E") : C("#15803D"); } }
        public static Color GreenBright { get { return IsDark ? C("#22C55E") : C("#16A34A"); } }
        public static Color Amber { get { return IsDark ? C("#F59E0B") : C("#D97706"); } }
        public static Color Teal { get { return IsDark ? C("#22D3EE") : C("#0891B2"); } }
        public static Color Bar { get { return IsDark ? C("#33415C") : C("#CBD5E1"); } }
        public static Color Stage { get { return IsDark ? C("#1E2536") : C("#EEF2F7"); } }
        public static Color RedSoft { get { return IsDark ? Color.FromArgb(36, 248, 113, 113) : Color.FromArgb(26, 220, 38, 38); } }
        public static Color AccentSoft { get { return IsDark ? Color.FromArgb(41, 59, 130, 246) : Color.FromArgb(23, 37, 99, 235); } }
        public static Color AmberSoft { get { return IsDark ? Color.FromArgb(38, 245, 158, 11) : Color.FromArgb(28, 217, 119, 6); } }

        /// <summary>DL Success color scale: &lt;50% red, smooth gradient 50-&gt;100%, near 100% emerald green.</summary>
        public static Color DlColor(double rate)
        {
            if (rate < 0.5) return Red;
            double h = Math.Round(Math.Min(1.0, Math.Max(0.0, (rate - 0.5) / 0.5)) * 142.0);
            double s = IsDark ? 0.74 : 0.72;
            double l = IsDark ? 0.48 : 0.37;
            return HslToColor(h, s, l);
        }

        /// <summary>High-contrast DL Success color for dark sidebar surfaces regardless of app theme.</summary>
        public static Color DlColorOnDark(double rate)
        {
            if (rate < 0.5) return C("#F87171");
            double h = Math.Round(Math.Min(1.0, Math.Max(0.0, (rate - 0.5) / 0.5)) * 142.0);
            return HslToColor(h, 0.74, 0.52);
        }

        public static Color FinalOkOnDark { get { return C("#22C55E"); } }

        public static Color DlBgColor(double rate)
        {
            Color c = DlColor(rate);
            byte a = (byte)(IsDark ? (rate < 0.5 ? 34 : 36) : (rate < 0.5 ? 23 : 26));
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static Color FinalOkColor { get { return Green; } }

        public static Color FinalOkBgColor
        {
            get
            {
                Color c = GreenBright;
                return Color.FromArgb((byte)(IsDark ? 36 : 26), c.R, c.G, c.B);
            }
        }

        /// <summary>
        /// Alpha-composites a semi-transparent color over an opaque backdrop into an opaque Color.
        /// Keeps WPF LinearGradientBrush stops opaque so gradients match CSS premultiplied-alpha interpolation.
        /// </summary>
        public static Color BlendOver(Color fg, Color bg)
        {
            double a = fg.A / 255.0;
            double inv = 1.0 - a;
            return Color.FromRgb(
                (byte)Math.Round(fg.R * a + bg.R * inv),
                (byte)Math.Round(fg.G * a + bg.G * inv),
                (byte)Math.Round(fg.B * a + bg.B * inv));
        }

        public static Color HslToColor(double hDeg, double s, double l)
        {
            double c = (1.0 - Math.Abs(2.0 * l - 1.0)) * s;
            double hp = (hDeg % 360.0) / 60.0;
            double x = c * (1.0 - Math.Abs(hp % 2.0 - 1.0));
            double r1 = 0, g1 = 0, b1 = 0;
            if (hp >= 0 && hp < 1) { r1 = c; g1 = x; }
            else if (hp < 2) { r1 = x; g1 = c; }
            else if (hp < 3) { g1 = c; b1 = x; }
            else if (hp < 4) { g1 = x; b1 = c; }
            else if (hp < 5) { r1 = x; b1 = c; }
            else { r1 = c; b1 = x; }
            double m = l - c / 2.0;
            return Color.FromRgb(
                (byte)Math.Round(Math.Max(0, Math.Min(255, (r1 + m) * 255.0))),
                (byte)Math.Round(Math.Max(0, Math.Min(255, (g1 + m) * 255.0))),
                (byte)Math.Round(Math.Max(0, Math.Min(255, (b1 + m) * 255.0))));
        }

        public static Color C(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static SolidColorBrush B(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static SolidColorBrush B(Color c, byte alpha)
        {
            var b = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
            b.Freeze();
            return b;
        }

        public static Pen P(Color c, double thickness)
        {
            var pen = new Pen(B(c), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            return pen;
        }

        public static Pen DashedPen(Color c, double thickness, double dash, double gap)
        {
            var pen = new Pen(B(c), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round,
                DashStyle = new DashStyle(new[] { dash, gap }, 0)
            };
            pen.Freeze();
            return pen;
        }

        public static FormattedText TextOf(string s, double size, Color color, bool bold)
        {
            return new FormattedText(s ?? "", CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI, Malgun Gothic"),
                    FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal,
                    FontStretches.Normal),
                size, B(color));
        }

        public static FormattedText SemiTextOf(string s, double size, Color color)
        {
            return new FormattedText(s ?? "", CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI, Malgun Gothic"),
                    FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                size, B(color));
        }

        public static string Pct1(double r) { return (r * 100.0).ToString("0.0") + "%"; }
        public static string Pct2(double r) { return (r * 100.0).ToString("0.00") + "%"; }
        public static string FmtInt(double n) { return Math.Round(n).ToString("N0", CultureInfo.InvariantCulture); }
    }

    internal static class Draw
    {
        public static StreamGeometry SmoothPath(IList<Point> points)
        {
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(points[0], false, false);
                if (points.Count == 2)
                {
                    ctx.LineTo(points[1], true, false);
                }
                else
                {
                    for (int i = 0; i < points.Count - 1; i++)
                    {
                        Point p0 = points[Math.Max(0, i - 1)];
                        Point p1 = points[i];
                        Point p2 = points[i + 1];
                        Point p3 = points[Math.Min(points.Count - 1, i + 2)];
                        var c1 = new Point(p1.X + (p2.X - p0.X) / 6.0, p1.Y + (p2.Y - p0.Y) / 6.0);
                        var c2 = new Point(p2.X - (p3.X - p1.X) / 6.0, p2.Y - (p3.Y - p1.Y) / 6.0);
                        ctx.BezierTo(c1, c2, p2, true, false);
                    }
                }
            }
            geo.Freeze();
            return geo;
        }

        public static void SmoothLine(DrawingContext dc, IList<Point> points, Color color, double thickness)
        {
            if (points == null || points.Count < 2) return;
            dc.DrawGeometry(null, Palette.P(color, thickness), SmoothPath(points));
        }

        public static void PolyLine(DrawingContext dc, IList<Point> points, Pen pen)
        {
            if (points == null || points.Count < 2) return;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(points[0], false, false);
                for (int i = 1; i < points.Count; i++) ctx.LineTo(points[i], true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(null, pen, geo);
        }

        public static void AreaUnder(DrawingContext dc, IList<Point> points, double baseY, Color color, byte alpha)
        {
            if (points == null || points.Count < 2) return;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(points[0].X, baseY), true, true);
                ctx.LineTo(points[0], true, false);
                if (points.Count == 2)
                {
                    ctx.LineTo(points[1], true, false);
                }
                else
                {
                    for (int i = 0; i < points.Count - 1; i++)
                    {
                        Point p0 = points[Math.Max(0, i - 1)];
                        Point p1 = points[i];
                        Point p2 = points[i + 1];
                        Point p3 = points[Math.Min(points.Count - 1, i + 2)];
                        var c1 = new Point(p1.X + (p2.X - p0.X) / 6.0, p1.Y + (p2.Y - p0.Y) / 6.0);
                        var c2 = new Point(p2.X - (p3.X - p1.X) / 6.0, p2.Y - (p3.Y - p1.Y) / 6.0);
                        ctx.BezierTo(c1, c2, p2, true, false);
                    }
                }
                ctx.LineTo(new Point(points[points.Count - 1].X, baseY), true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(Palette.B(color, alpha), null, geo);
        }

        public static void RoundedTopBar(DrawingContext dc, Brush brush, Rect rect, double radius)
        {
            if (rect.Height <= 0 || rect.Width <= 0) return;
            double r = Math.Min(radius, Math.Min(rect.Width / 2.0, rect.Height / 2.0));
            if (r <= 0.25)
            {
                dc.DrawRectangle(brush, null, rect);
                return;
            }
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(rect.Left, rect.Bottom), true, true);
                ctx.LineTo(new Point(rect.Left, rect.Top + r), true, false);
                ctx.ArcTo(new Point(rect.Left + r, rect.Top), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
                if (rect.Right - r > rect.Left + r)
                    ctx.LineTo(new Point(rect.Right - r, rect.Top), true, false);
                ctx.ArcTo(new Point(rect.Right, rect.Top + r), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(rect.Right, rect.Bottom), true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(brush, null, geo);
        }

        public static void RoundedRightBar(DrawingContext dc, Brush brush, Rect rect, double radius)
        {
            if (rect.Height <= 0 || rect.Width <= 0) return;
            double r = Math.Min(radius, Math.Min(rect.Width / 2.0, rect.Height / 2.0));
            if (r <= 0.25)
            {
                dc.DrawRectangle(brush, null, rect);
                return;
            }
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(rect.Left, rect.Top), true, true);
                ctx.LineTo(new Point(rect.Right - r, rect.Top), true, false);
                ctx.ArcTo(new Point(rect.Right, rect.Top + r), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
                if (rect.Bottom - r > rect.Top + r)
                    ctx.LineTo(new Point(rect.Right, rect.Bottom - r), true, false);
                ctx.ArcTo(new Point(rect.Right - r, rect.Bottom), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(rect.Left, rect.Bottom), true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(brush, null, geo);
        }

        public static void RoundedLeftBar(DrawingContext dc, Brush brush, Rect rect, double radius)
        {
            if (rect.Height <= 0 || rect.Width <= 0) return;
            double r = Math.Min(radius, Math.Min(rect.Width / 2.0, rect.Height / 2.0));
            if (r <= 0.25)
            {
                dc.DrawRectangle(brush, null, rect);
                return;
            }
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(rect.Right, rect.Top), true, true);
                ctx.LineTo(new Point(rect.Right, rect.Bottom), true, false);
                ctx.LineTo(new Point(rect.Left + r, rect.Bottom), true, false);
                ctx.ArcTo(new Point(rect.Left, rect.Bottom - r), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
                if (rect.Bottom - r > rect.Top + r)
                    ctx.LineTo(new Point(rect.Left, rect.Top + r), true, false);
                ctx.ArcTo(new Point(rect.Left + r, rect.Top), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(brush, null, geo);
        }

        public static double Clamp(double v, double lo, double hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }

    /// <summary>
    /// Dual-Band Collision-Safe Daily Trend Chart:
    /// Upper band: zoomed Final OK% (teal) &amp; DL Success% (green).
    /// Lower band: daily volume bars + Vision NG% (red, 2 decimals).
    /// </summary>
    public class DailyTrendChart : FrameworkElement
    {
        public List<DayStat> Data;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 80 || h < 100 || Data == null || Data.Count == 0) return;

            double padL = 10, padR = 48;
            double split = Math.Round(h * 0.54);
            int n = Data.Count;
            double step = (w - padL - padR) / Math.Max(n, 1);
            Func<int, double> X = i => padL + step * i + step / 2.0;

            // Upper band: Quality lines (DL Success % + Final OK %)
            double qMin = 1.0, qMax = 1.0;
            foreach (DayStat d in Data)
            {
                if (d.Stat.FinalOkRate < qMin) qMin = d.Stat.FinalOkRate;
                if (d.Stat.VisionNg > 0 && d.Stat.RescueRate < qMin) qMin = d.Stat.RescueRate;
            }
            qMin = Math.Max(0.0, Math.Floor((qMin - 0.02) * 20.0) / 20.0);
            if (qMax - qMin < 0.05) qMin = Math.Max(0.0, qMax - 0.05);

            double qTop = 18, qBot = split - 18;
            Func<double, double> yQ = v => qTop + (qBot - qTop) * (1.0 - (Draw.Clamp(v, qMin, qMax) - qMin) / (qMax - qMin));

            Pen gridPen = Palette.P(Palette.Line, 1);
            foreach (double v in new[] { qMax, (qMax + qMin) / 2.0, qMin })
            {
                double y = yQ(v);
                dc.DrawLine(gridPen, new Point(padL, y), new Point(w - padR + 4, y));
                var ft = Palette.TextOf(Palette.Pct1(v), 10, Palette.Muted, false);
                dc.DrawText(ft, new Point(w - padR + 8, y - ft.Height / 2));
            }

            var finPts = new List<Point>(n);
            var dlPtsAll = new Point?[n];
            var dlPts = new List<Point>();
            for (int i = 0; i < n; i++)
            {
                finPts.Add(new Point(X(i), yQ(Data[i].Stat.FinalOkRate)));
                if (Data[i].Stat.VisionNg > 0)
                {
                    var p = new Point(X(i), yQ(Data[i].Stat.RescueRate));
                    dlPtsAll[i] = p;
                    dlPts.Add(p);
                }
            }

            Color cFin = Palette.Teal;
            Color cDl = Palette.GreenBright;
            Color cNg = Palette.Red;

            Draw.AreaUnder(dc, finPts, qBot, cFin, (byte)(Palette.IsDark ? 20 : 18));
            Draw.SmoothLine(dc, finPts, cFin, 2.4);
            Draw.SmoothLine(dc, dlPts, cDl, 2.4);

            int lblEvery = n > 9 ? (int)Math.Ceiling(n / 7.0) : 1;
            Pen ringPen = Palette.P(Palette.Panel, 1.6);
            for (int i = 0; i < n; i++)
            {
                Point fp = finPts[i];
                Point? dp = dlPtsAll[i];
                dc.DrawEllipse(Palette.B(cFin), ringPen, fp, 3.6, 3.6);
                if (dp.HasValue) dc.DrawEllipse(Palette.B(cDl), ringPen, dp.Value, 3.6, 3.6);

                if (i % lblEvery == 0 || i == n - 1)
                {
                    bool close = dp.HasValue && Math.Abs(fp.Y - dp.Value.Y) < 16;
                    var fLbl = Palette.TextOf(Palette.Pct1(Data[i].Stat.FinalOkRate), 10, cFin, true);
                    double fy = close ? Math.Min(fp.Y, dp.Value.Y) - fLbl.Height - 4 : Math.Max(2, fp.Y - fLbl.Height - 4);
                    double fx = Draw.Clamp(fp.X - fLbl.Width / 2, padL, w - padR - fLbl.Width);
                    dc.DrawText(fLbl, new Point(fx, fy));

                    if (dp.HasValue)
                    {
                        var dLbl = Palette.TextOf(Palette.Pct1(Data[i].Stat.RescueRate), 10, cDl, true);
                        double dy = close ? Math.Max(fp.Y, dp.Value.Y) + 5 : Math.Min(qBot + 2, dp.Value.Y + 5);
                        double dx = Draw.Clamp(dp.Value.X - dLbl.Width / 2, padL, w - padR - dLbl.Width);
                        dc.DrawText(dLbl, new Point(dx, dy));
                    }
                }
            }

            // Divider
            dc.DrawLine(gridPen, new Point(padL, split), new Point(w - padR + 4, split));

            // Lower band: volume bars + Vision NG% (2 decimals)
            int maxB = Math.Max(1, Data.Max(d => d.Stat.Total));
            double maxNg = Math.Max(0.005, Data.Max(d => d.Stat.NgRate)) * 1.3;
            double bTop = split + 16, bBot = h - 24;
            double bw = Math.Min(44, step * 0.54);
            Brush barBrush = Palette.B(Palette.Bar, (byte)(Palette.IsDark ? 166 : 192));

            var ngPts = new List<Point>(n);
            for (int i = 0; i < n; i++)
            {
                DayStat d = Data[i];
                double cx = X(i);
                double bh = Math.Max(3, (bBot - bTop) * d.Stat.Total / maxB);
                Draw.RoundedTopBar(dc, barBrush, new Rect(cx - bw / 2, bBot - bh, bw, bh), 5);

                if (i % lblEvery == 0 || i == n - 1)
                {
                    var dTxt = Palette.SemiTextOf(d.Date.ToString("dd/MM"), 9.5, Palette.Muted);
                    dc.DrawText(dTxt, new Point(cx - dTxt.Width / 2, h - 16));
                    if (bh > 18)
                    {
                        var cTxt = Palette.SemiTextOf(Palette.FmtInt(d.Stat.Total), 9, Palette.Muted);
                        dc.DrawText(cTxt, new Point(cx - cTxt.Width / 2, bBot - cTxt.Height - 2));
                    }
                }
                ngPts.Add(new Point(cx, bTop + (bBot - bTop) * (1.0 - d.Stat.NgRate / maxNg)));
            }

            Draw.SmoothLine(dc, ngPts, cNg, 2.4);
            for (int i = 0; i < n; i++)
            {
                Point p = ngPts[i];
                dc.DrawEllipse(Palette.B(cNg), ringPen, p, 3.4, 3.4);
                if (i % lblEvery == 0 || i == n - 1)
                {
                    var nTxt = Palette.TextOf(Palette.Pct2(Data[i].Stat.NgRate), 10, cNg, true);
                    double nx = Draw.Clamp(p.X - nTxt.Width / 2, padL, w - padR - nTxt.Width);
                    double ny = Math.Max(split + 3, p.Y - nTxt.Height - 4);
                    dc.DrawText(nTxt, new Point(nx, ny));
                }
            }

            var topNgLbl = Palette.TextOf(Palette.Pct2(maxNg), 10, Palette.Muted, false);
            dc.DrawText(topNgLbl, new Point(w - padR + 8, bTop - topNgLbl.Height / 2));
            var botNgLbl = Palette.TextOf("0.00%", 10, Palette.Muted, false);
            dc.DrawText(botNgLbl, new Point(w - padR + 8, bBot - botNgLbl.Height / 2));
        }
    }

    /// <summary>
    /// Interactive 8-position Mark Position Map matching preview/vision-doctor-preview.html:
    /// Canonical substrate layout, point clouds (Vision OK / DL Success / Manual-Fail),
    /// crisp outside pill labels (NG% to 2 decimals), instant hover tooltip, and click-to-filter.
    /// </summary>
    public class MarkPositionMapControl : FrameworkElement
    {
        private class NodeInfo
        {
            public string Name;
            public string ShortName;
            public double Fx, Fy;
            public double X, Y;
            public List<MatchingRecord> Records;
            public Summary Stat;
            public int Outliers;
            public double? AlignScore;
        }

        private static readonly Dictionary<string, Point> Schematic =
            new Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase)
            {
                { "TARGET_0", new Point(0.10, 0.26) },
                { "OBJECT_1", new Point(0.37, 0.22) },
                { "OBJECT_0", new Point(0.63, 0.22) },
                { "TARGET_1", new Point(0.90, 0.26) },
                { "TARGET_2", new Point(0.10, 0.74) },
                { "OBJECT_3", new Point(0.37, 0.78) },
                { "OBJECT_2", new Point(0.63, 0.78) },
                { "TARGET_3", new Point(0.90, 0.74) }
            };

        private static readonly string[] PerimeterOrder =
            { "TARGET_0", "OBJECT_1", "OBJECT_0", "TARGET_1", "TARGET_3", "OBJECT_2", "OBJECT_3", "TARGET_2" };

        private readonly List<NodeInfo> _nodes = new List<NodeInfo>();
        private NodeInfo _hovered;
        private Point _mousePos;
        private string _lastFooter = "";

        public IList<MatchingRecord> Records;
        public IList<AlignRecord> AlignRecords;
        public string SelectedMarkPos = "";
        public double OutlierCutoffPx = 100.0;
        public double NgAlertThreshold = 0.03;
        public bool IsKo = false;

        public event Action<string> MarkPosClicked;
        public event Action<string> FooterUpdated;

        public MarkPositionMapControl()
        {
            MouseMove += OnMouseMove;
            MouseLeave += OnMouseLeave;
            MouseLeftButtonUp += OnMouseLeftButtonUp;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            _mousePos = e.GetPosition(this);
            NodeInfo hit = HitTestNode(_mousePos);
            Cursor = hit != null ? Cursors.Hand : Cursors.Arrow;
            if (hit != _hovered || hit != null)
            {
                _hovered = hit;
                InvalidateVisual();
            }
        }

        private void OnMouseLeave(object sender, MouseEventArgs e)
        {
            if (_hovered != null)
            {
                _hovered = null;
                Cursor = Cursors.Arrow;
                InvalidateVisual();
            }
        }

        private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            NodeInfo hit = HitTestNode(e.GetPosition(this));
            if (hit != null && MarkPosClicked != null)
                MarkPosClicked(hit.Name);
        }

        private NodeInfo HitTestNode(Point p)
        {
            foreach (NodeInfo n in _nodes)
            {
                double dist = Math.Sqrt((n.X - p.X) * (n.X - p.X) + (n.Y - p.Y) * (n.Y - p.Y));
                if (dist < 24) return n;
                double pillY = n.Fy < 0.5 ? n.Y - 33 : n.Y + 33;
                if (Math.Abs(n.X - p.X) < 42 && Math.Abs(pillY - p.Y) < 17) return n;
            }
            return null;
        }

        public string ComputeFooterSummary()
        {
            if (_nodes.Count == 0) return "";
            NodeInfo weak = _nodes.Where(n => n.Stat.Total > 0)
                .OrderByDescending(n => n.Stat.NgRate).FirstOrDefault();
            int maxOut = _nodes.Max(n => n.Outliers);
            NodeInfo hot = maxOut > 0 ? _nodes.FirstOrDefault(n => n.Outliers == maxOut) : null;
            string s = "";
            if (weak != null)
            {
                string dl = weak.Stat.VisionNg > 0 ? Palette.Pct1(weak.Stat.RescueRate) : "—";
                s = IsKo
                    ? string.Format("최약: {0} {1} (DL {2})", weak.ShortName, Palette.Pct2(weak.Stat.NgRate), dl)
                    : string.Format("Weakest: {0} {1} (DL {2})", weak.ShortName, Palette.Pct2(weak.Stat.NgRate), dl);
            }
            if (hot != null)
            {
                s += IsKo
                    ? string.Format(" · 이상치: {0} ({1:N0})", hot.ShortName, hot.Outliers)
                    : string.Format(" · Outliers: {0} ({1:N0})", hot.ShortName, hot.Outliers);
            }
            return s;
        }

        private static double Hash01(string s)
        {
            uint v = 2166136261u;
            for (int i = 0; i < s.Length; i++)
            {
                v ^= s[i];
                unchecked { v *= 16777619u; }
            }
            return (v % 10000u) / 10000.0;
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            // Transparent fill so hit-testing works across entire area.
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
            if (w < 120 || h < 120) return;

            var camScores = new Dictionary<string, List<double>>(StringComparer.Ordinal);
            if (AlignRecords != null)
            {
                foreach (AlignRecord a in AlignRecords)
                {
                    foreach (AlignCamEntry c in a.Cams)
                    {
                        if (string.IsNullOrWhiteSpace(c.Name) || c.Score <= 0) continue;
                        List<double> list;
                        if (!camScores.TryGetValue(c.Name, out list))
                        {
                            list = new List<double>();
                            camScores[c.Name] = list;
                        }
                        list.Add(c.Score);
                    }
                }
            }

            var recByMp = new Dictionary<string, List<MatchingRecord>>(StringComparer.Ordinal);
            if (Records != null)
            {
                foreach (MatchingRecord r in Records)
                {
                    if (string.IsNullOrWhiteSpace(r.MarkPos)) continue;
                    List<MatchingRecord> list;
                    if (!recByMp.TryGetValue(r.MarkPos, out list))
                    {
                        list = new List<MatchingRecord>();
                        recByMp[r.MarkPos] = list;
                    }
                    list.Add(r);
                }
            }

            var names = new List<string>(camScores.Keys.Union(recByMp.Keys, StringComparer.Ordinal));
            names.Sort(StringComparer.Ordinal);

            double padX = Math.Max(28, Math.Min(42, Math.Round(w * 0.075)));
            double padTop = 38, padBot = 38;
            double plotW = Math.Max(140, w - 2 * padX);
            double plotH = Math.Max(96, h - padTop - padBot);
            Func<double, double> X = v => padX + plotW * v;
            Func<double, double> Y = v => padTop + plotH * v;

            var unknown = names.Where(nm => !Schematic.ContainsKey(MatchingRecord.ShortMp(nm))).ToList();
            _nodes.Clear();
            foreach (string nm in names)
            {
                string sh = MatchingRecord.ShortMp(nm);
                Point coord;
                if (!Schematic.TryGetValue(sh, out coord))
                {
                    int ui = unknown.IndexOf(nm);
                    int cols = Math.Max(1, (int)Math.Ceiling(unknown.Count / 2.0));
                    int row = ui < cols ? 0 : 1;
                    int col = ui % cols;
                    coord = new Point(cols == 1 ? 0.5 : 0.15 + 0.7 * col / (cols - 1), row == 0 ? 0.24 : 0.76);
                }
                List<MatchingRecord> rs;
                if (!recByMp.TryGetValue(nm, out rs)) rs = new List<MatchingRecord>();
                Summary st = Statistics.Summarize(rs);
                int outliers = rs.Count(r => !double.IsNaN(r.DeviationMarkDl) && r.DeviationMarkDl > OutlierCutoffPx);
                List<double> scList;
                double? avgSc = camScores.TryGetValue(nm, out scList) && scList.Count > 0
                    ? (double?)Statistics.Mean(scList) : null;

                _nodes.Add(new NodeInfo
                {
                    Name = nm,
                    ShortName = sh,
                    Fx = coord.X,
                    Fy = coord.Y,
                    X = X(coord.X),
                    Y = Y(coord.Y),
                    Records = rs,
                    Stat = st,
                    Outliers = outliers,
                    AlignScore = avgSc
                });
            }

            // Substrate rectangle
            var subRect = new Rect(X(0.06), Y(0.16), plotW * 0.88, plotH * 0.68);
            dc.DrawRoundedRectangle(Palette.B(Palette.PanelSub), Palette.P(Palette.Line, 1.2), subRect, 10, 10);

            // Subtle dashed center crosshairs
            Pen dashPen = Palette.DashedPen(Palette.Line, 1, 4, 4);
            dc.DrawLine(dashPen, new Point(subRect.Left + subRect.Width / 2, subRect.Top + 8),
                new Point(subRect.Left + subRect.Width / 2, subRect.Bottom - 8));
            dc.DrawLine(dashPen, new Point(subRect.Left + 8, subRect.Top + subRect.Height / 2),
                new Point(subRect.Right - 8, subRect.Top + subRect.Height / 2));

            // Perimeter polygon connecting the 8 canonical nodes
            var byShort = new Dictionary<string, NodeInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (NodeInfo n in _nodes) byShort[n.ShortName] = n;
            var polyPts = new List<Point>();
            foreach (string k in PerimeterOrder)
            {
                NodeInfo n;
                if (byShort.TryGetValue(k, out n)) polyPts.Add(new Point(n.X, n.Y));
            }
            if (polyPts.Count >= 3)
            {
                var geo = new StreamGeometry();
                using (StreamGeometryContext ctx = geo.Open())
                {
                    ctx.BeginFigure(polyPts[0], false, true);
                    for (int i = 1; i < polyPts.Count; i++) ctx.LineTo(polyPts[i], true, false);
                }
                geo.Freeze();
                dc.DrawGeometry(null, Palette.P(Color.FromArgb(165, Palette.LineStrong.R, Palette.LineStrong.G, Palette.LineStrong.B), 1.25), geo);
            }

            // Point clouds: Vision OK (grey) + DL Success (blue) + Manual/DL fail (red)
            int budget = 1600;
            int okTotal = _nodes.Sum(n => n.Stat.VisionOk);
            int ngTotal = _nodes.Sum(n => n.Stat.VisionNg + n.Stat.Manual);
            int okStep = Math.Max(1, (int)Math.Ceiling((double)okTotal / Math.Max(1, budget - ngTotal)));
            double spreadX = Math.Max(22, Math.Min(44, plotW * 0.075));
            double spreadY = Math.Max(14, Math.Min(26, plotH * 0.14));

            Brush okBrush = Palette.B(Palette.C("#94A3B8"), (byte)(Palette.IsDark ? 46 : 41));
            Brush dlBrush = Palette.B(Palette.Accent, 240);
            Brush redBrush = Palette.B(Palette.Red, 240);

            foreach (NodeInfo n in _nodes)
            {
                int okSeen = 0;
                for (int pass = 0; pass <= 1; pass++)
                {
                    foreach (MatchingRecord r in n.Records)
                    {
                        bool isOk = r.Outcome == Outcome.VisionOk;
                        if (pass == 0 && !isOk) continue;
                        if (pass == 1 && isOk) continue;
                        if (isOk && (okSeen++ % okStep) != 0) continue;
                        if (budget-- <= 0) break;

                        double ox, oy;
                        if (r.HasDl)
                        {
                            double dx = r.DlX - r.MarkX, dy = r.DlY - r.MarkY;
                            double d = Math.Sqrt(dx * dx + dy * dy);
                            if (d < 1e-6) d = 1;
                            double m = Math.Min(10.0 + d * 0.15, spreadX * 1.08);
                            ox = dx / d * m;
                            oy = dy / d * m * 0.66;
                        }
                        else
                        {
                            long ticks = r.DateTime.Ticks;
                            double a = Hash01(r.CellId + ticks) * Math.PI * 2.0;
                            double rad = Math.Sqrt(Hash01(r.CellId + "r" + ticks));
                            ox = Math.Cos(a) * rad * spreadX;
                            oy = Math.Sin(a) * rad * spreadY;
                        }

                        double px = Draw.Clamp(n.X + ox, 8, w - 8);
                        double py = Draw.Clamp(n.Y + oy, 8, h - 8);
                        double radius = isOk ? 1.6 : 3.3;
                        Brush b = isOk ? okBrush : (r.Outcome == Outcome.DlRescued ? dlBrush : redBrush);
                        dc.DrawEllipse(b, null, new Point(px, py), radius, radius);
                    }
                }
            }

            // Center anchor nodes + crisp outside pill labels
            double maxNgRate = _nodes.Count > 0 ? _nodes.Max(n => n.Stat.NgRate) : 0;
            foreach (NodeInfo n in _nodes)
            {
                bool sel = !string.IsNullOrEmpty(SelectedMarkPos) &&
                    string.Equals(SelectedMarkPos, n.Name, StringComparison.Ordinal);
                bool isHot = n.Stat.NgRate > 0 && n.Stat.NgRate >= maxNgRate * 0.95 && n.Stat.NgRate > 0.01;

                Color strokeCol = sel ? Palette.Accent : (isHot ? Palette.Red : Palette.LineStrong);
                dc.DrawEllipse(Palette.B(Palette.Panel), Palette.P(strokeCol, sel ? 2.5 : 1.8),
                    new Point(n.X, n.Y), sel ? 7.5 : 5, sel ? 7.5 : 5);
                if (sel)
                {
                    dc.DrawEllipse(null, Palette.P(Color.FromArgb(115, Palette.Accent.R, Palette.Accent.G, Palette.Accent.B), 1.5),
                        new Point(n.X, n.Y), 13, 13);
                }

                bool above = n.Fy < 0.5;
                string l1 = n.ShortName;
                string l2 = n.Stat.Total > 0 ? "NG " + Palette.Pct2(n.Stat.NgRate) : "—";
                var ft1 = Palette.TextOf(l1, 10, Palette.Text, true);
                bool ngHot = n.Stat.NgRate > 0 && (n.Stat.NgRate >= maxNgRate * 0.85 || n.Stat.NgRate > NgAlertThreshold);
                var ft2 = Palette.SemiTextOf(l2, 9.5, ngHot ? Palette.Red : Palette.Muted);

                double boxW = Math.Max(ft1.Width, ft2.Width) + 14;
                double boxH = 27;
                double lx = Draw.Clamp(n.X, boxW / 2 + 4, w - boxW / 2 - 4);
                double ly = above ? Math.Max(boxH / 2 + 3, n.Y - 33) : Math.Min(h - boxH / 2 - 3, n.Y + 33);

                dc.DrawLine(Palette.P(sel ? Palette.Accent : Palette.LineStrong, 1),
                    new Point(n.X, above ? n.Y - 6 : n.Y + 6),
                    new Point(lx, above ? ly + boxH / 2 : ly - boxH / 2));

                Color pillBorder = sel ? Palette.Accent
                    : (isHot ? Color.FromArgb(115, Palette.Red.R, Palette.Red.G, Palette.Red.B) : Palette.Line);
                dc.DrawRoundedRectangle(Palette.B(Palette.Panel, 245), Palette.P(pillBorder, sel ? 1.6 : 1),
                    new Rect(lx - boxW / 2, ly - boxH / 2, boxW, boxH), 7, 7);

                dc.DrawText(ft1, new Point(lx - ft1.Width / 2, ly - boxH / 2 + 1.5));
                dc.DrawText(ft2, new Point(lx - ft2.Width / 2, ly + 0.5));
            }

            // Floating hover tooltip (matches HTML #rectTip)
            if (_hovered != null)
            {
                NodeInfo hn = _hovered;
                string line1 = string.Format("{0} · n={1}", hn.ShortName, Palette.FmtInt(hn.Stat.Total));
                string dlStr = hn.Stat.VisionNg > 0 ? Palette.Pct1(hn.Stat.RescueRate) : "—";
                string line2 = string.Format("NG {0} ({1}) · DL {2}",
                    Palette.Pct2(hn.Stat.NgRate), Palette.FmtInt(hn.Stat.VisionNg), dlStr);
                string outLbl = IsKo
                    ? string.Format("이상치 Δ>{0:0}px: {1}", OutlierCutoffPx, Palette.FmtInt(hn.Outliers))
                    : string.Format("Outliers Δ>{0:0}px: {1}", OutlierCutoffPx, Palette.FmtInt(hn.Outliers));
                string line3 = outLbl + (hn.AlignScore.HasValue ? " · Align " + hn.AlignScore.Value.ToString("0.000") : "");

                Color tipText = Palette.C("#F8FAFC");
                var t1 = Palette.TextOf(line1, 11, tipText, true);
                var t2 = Palette.SemiTextOf(line2, 10.5, Palette.C("#CBD5E1"));
                var t3 = Palette.SemiTextOf(line3, 10.5, Palette.C("#94A3B8"));

                double tw = Math.Max(t1.Width, Math.Max(t2.Width, t3.Width)) + 20;
                double th = t1.Height + t2.Height + t3.Height + 18;
                double tx = Draw.Clamp(_mousePos.X + 14, 6, Math.Max(6, w - tw - 6));
                double ty = Draw.Clamp(_mousePos.Y - 12, 6, Math.Max(6, h - th - 6));

                dc.DrawRoundedRectangle(Palette.B(Palette.C("#0F1420"), 242),
                    Palette.P(Color.FromArgb(40, 255, 255, 255), 1),
                    new Rect(tx, ty, tw, th), 9, 9);
                dc.DrawText(t1, new Point(tx + 10, ty + 7));
                dc.DrawText(t2, new Point(tx + 10, ty + 7 + t1.Height + 2));
                dc.DrawText(t3, new Point(tx + 10, ty + 7 + t1.Height + t2.Height + 4));
            }

            if (FooterUpdated != null)
            {
                string f = ComputeFooterSummary();
                if (f != _lastFooter)
                {
                    _lastFooter = f;
                    FooterUpdated(f);
                }
            }
        }
    }

    /// <summary>24-hour Vision NG% &amp; Volume bar + curve chart.</summary>
    public class HourlyNgChart : FrameworkElement
    {
        public List<HourStat> Hours;
        public HourStat PeakHour;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 100 || h < 80 || Hours == null || Hours.Count == 0) return;

            double padL = 38, padR = 46, padB = 24, top = 22;
            double plotH = h - padB - top;
            int maxN = Math.Max(1, Hours.Max(o => o.Stat.Total));
            double maxNg = Math.Max(0.005, Hours.Max(o => o.Stat.NgRate)) * 1.28;
            double step = (w - padL - padR) / 24.0;
            double bw = Math.Max(4, step * 0.66);
            Color cNg = Palette.Red;

            Pen gridPen = Palette.P(Palette.Line, 1);
            foreach (double f in new[] { 0.0, 0.5, 1.0 })
            {
                double y = top + plotH * f;
                dc.DrawLine(gridPen, new Point(padL, y), new Point(w - padR, y));
                var lf = Palette.TextOf(Palette.FmtInt(maxN * (1.0 - f)), 9.5, Palette.Muted, false);
                dc.DrawText(lf, new Point(padL - lf.Width - 5, y - lf.Height / 2));
                var rf = Palette.TextOf(Palette.Pct2(maxNg * (1.0 - f)), 9.5, Palette.Muted, false);
                dc.DrawText(rf, new Point(w - padR + 5, y - rf.Height / 2));
            }

            Brush barNormal = Palette.B(Palette.Bar, (byte)(Palette.IsDark ? 140 : 192));
            Brush barPeak = Palette.B(cNg, 224);
            var pts = new List<Point>();

            for (int i = 0; i < Hours.Count; i++)
            {
                HourStat o = Hours[i];
                double x = padL + i * step + (step - bw) / 2.0;
                double bh = plotH * o.Stat.Total / maxN;
                bool isPeak = PeakHour != null && o.Hour == PeakHour.Hour;
                if (o.Stat.Total > 0)
                {
                    Draw.RoundedTopBar(dc, isPeak ? barPeak : barNormal,
                        new Rect(x, top + plotH - Math.Max(bh, 2), bw, Math.Max(bh, 2)), 3);
                    pts.Add(new Point(padL + i * step + step / 2.0,
                        top + plotH * (1.0 - o.Stat.NgRate / maxNg)));
                }
                if (i % 3 == 0 || i == 23)
                {
                    var hl = Palette.TextOf(o.Hour.ToString("00"), 9.5, Palette.Muted, false);
                    dc.DrawText(hl, new Point(x + bw / 2 - hl.Width / 2, h - 16));
                }
            }

            Draw.SmoothLine(dc, pts, cNg, 2.1);

            if (PeakHour != null)
            {
                double px = padL + PeakHour.Hour * step + step / 2.0;
                double py = top + plotH * (1.0 - PeakHour.Stat.NgRate / maxNg);
                dc.DrawEllipse(Palette.B(cNg), Palette.P(Palette.Panel, 1.8), new Point(px, py), 4.2, 4.2);
                string callout = string.Format("{0:00}h · {1}", PeakHour.Hour, Palette.Pct2(PeakHour.Stat.NgRate));
                var ct = Palette.TextOf(callout, 10, cNg, true);
                double cx = Draw.Clamp(px - ct.Width / 2, padL + 2, w - padR - ct.Width - 2);
                double cy = Math.Max(2, py - ct.Height - 5);
                dc.DrawText(ct, new Point(cx, cy));
            }
        }
    }

    /// <summary>NG% Heatmap — Hour × MarkPos (up to 8 positions × 24 hours).</summary>
    public class MarkPosHeatmapControl : FrameworkElement
    {
        public List<string> MarkPositions = new List<string>();
        public double[,] Rates;
        public double MaxRate = 0.005;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 120 || h < 60 || MarkPositions == null || MarkPositions.Count == 0 || Rates == null) return;

            double padL = 78, padR = 10, padT = 8, padB = 24;
            double cellW = (w - padL - padR) / 24.0;
            double cellH = Math.Max(12, (h - padT - padB) / Math.Max(MarkPositions.Count, 1));
            double mx = Math.Max(0.005, MaxRate);

            for (int i = 0; i < MarkPositions.Count; i++)
            {
                double y = padT + i * cellH;
                var nm = Palette.SemiTextOf(MatchingRecord.ShortMp(MarkPositions[i]), 10, Palette.Ink2);
                dc.DrawText(nm, new Point(Math.Max(0, padL - nm.Width - 7), y + cellH / 2 - nm.Height / 2));

                for (int hh = 0; hh < 24; hh++)
                {
                    double ratio = Rates[i, hh] / mx;
                    Brush fill;
                    if (ratio < 0.04)
                    {
                        fill = Palette.B(Palette.Stage);
                    }
                    else
                    {
                        byte alpha = Palette.IsDark
                            ? (byte)Math.Round(255 * Math.Min(1.0, 0.16 + ratio * 0.80))
                            : (byte)Math.Round(255 * Math.Min(1.0, 0.14 + ratio * 0.84));
                        fill = Palette.B(Palette.Red, alpha);
                    }
                    double cw = Math.Max(2, cellW - 2);
                    double ch = Math.Max(4, cellH - 2);
                    double cr = Math.Min(3.0, Math.Min(cw / 2.0, ch / 2.0));
                    dc.DrawRoundedRectangle(fill, null,
                        new Rect(padL + hh * cellW + 1, y + 1, cw, ch), cr, cr);
                }
            }

            foreach (int hh in new[] { 0, 3, 6, 9, 12, 15, 18, 21, 23 })
            {
                var ht = Palette.TextOf(hh.ToString("00"), 9.5, Palette.Muted, false);
                dc.DrawText(ht, new Point(padL + hh * cellW + cellW / 2 - ht.Width / 2, h - 16));
            }
        }
    }

    /// <summary>SPC p-chart — Daily NG% with 3σ UCL/LCL control envelope.</summary>
    public class SpcChart : FrameworkElement
    {
        public List<SpcPoint> Points;
        public double MeanRate;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 100 || h < 80 || Points == null || Points.Count == 0) return;

            double padL = 48, padR = 16, padB = 24, top = 18;
            double plotH = h - padB - top;
            double mx = Math.Max(0.005, Points.Max(d => Math.Max(d.Rate, d.Ucl))) * 1.2;
            int n = Points.Count;

            Func<int, double> X = i => padL + (w - padL - padR) * (n < 2 ? 0.5 : (double)i / (n - 1));
            Func<double, double> Y = v => top + plotH * (1.0 - Math.Max(0.0, v) / mx);

            Pen gridPen = Palette.P(Palette.Line, 1);
            foreach (double v in new[] { 0.0, mx / 2.0, mx })
            {
                double y = Y(v);
                dc.DrawLine(gridPen, new Point(padL, y), new Point(w - padR, y));
                var ft = Palette.TextOf(Palette.Pct2(v), 9.5, Palette.Muted, false);
                dc.DrawText(ft, new Point(padL - ft.Width - 6, y - ft.Height / 2));
            }

            // Shaded 3-sigma envelope
            if (n > 1)
            {
                var env = new StreamGeometry();
                using (StreamGeometryContext ctx = env.Open())
                {
                    ctx.BeginFigure(new Point(X(0), Y(Points[0].Ucl)), true, true);
                    for (int i = 1; i < n; i++) ctx.LineTo(new Point(X(i), Y(Points[i].Ucl)), true, false);
                    for (int i = n - 1; i >= 0; i--) ctx.LineTo(new Point(X(i), Y(Points[i].Lcl)), true, false);
                }
                env.Freeze();
                dc.DrawGeometry(Palette.B(Palette.Accent, (byte)(Palette.IsDark ? 20 : 15)), null, env);
            }

            var uclPts = new List<Point>(n);
            var lclPts = new List<Point>(n);
            var meanPts = new List<Point>(n);
            var ratePts = new List<Point>(n);
            for (int i = 0; i < n; i++)
            {
                double x = X(i);
                uclPts.Add(new Point(x, Y(Points[i].Ucl)));
                lclPts.Add(new Point(x, Y(Points[i].Lcl)));
                meanPts.Add(new Point(x, Y(MeanRate)));
                ratePts.Add(new Point(x, Y(Points[i].Rate)));
            }

            Draw.PolyLine(dc, uclPts, Palette.DashedPen(Palette.Red, 1.5, 5, 4));
            Draw.PolyLine(dc, lclPts, Palette.DashedPen(Palette.Red, 1.5, 5, 4));
            Draw.PolyLine(dc, meanPts, Palette.DashedPen(Palette.GreenBright, 1.5, 3, 3));
            Draw.PolyLine(dc, ratePts, Palette.P(Palette.Accent, 2.3));

            int every = n > 8 ? (int)Math.Ceiling(n / 7.0) : 1;
            Pen ringPen = Palette.P(Palette.Panel, 1.5);
            for (int i = 0; i < n; i++)
            {
                SpcPoint d = Points[i];
                Point pt = ratePts[i];
                double rad = d.IsOut ? 4.8 : 3.4;
                dc.DrawEllipse(Palette.B(d.IsOut ? Palette.Red : Palette.Accent), ringPen, pt, rad, rad);

                if (i % every == 0 || i == n - 1)
                {
                    var dl = Palette.TextOf(d.Date.ToString("dd/MM"), 9.5, Palette.Muted, false);
                    dc.DrawText(dl, new Point(pt.X - dl.Width / 2, h - 16));
                }
                if (d.IsOut)
                {
                    var ol = Palette.TextOf(Palette.Pct2(d.Rate), 10, Palette.Red, true);
                    double ox = Draw.Clamp(pt.X - ol.Width / 2, padL, w - padR - ol.Width);
                    double oy = Math.Max(2, pt.Y - ol.Height - 5);
                    dc.DrawText(ol, new Point(ox, oy));
                }
            }

            var topL = Palette.SemiTextOf("UCL / LCL (3σ)", 9.5, Palette.Red);
            dc.DrawText(topL, new Point(padL + 4, 2));
            var topR = Palette.SemiTextOf("p̄ " + Palette.Pct2(MeanRate), 9.5, Palette.GreenBright);
            dc.DrawText(topR, new Point(w - padR - topR.Width, 2));
        }
    }

    /// <summary>Cumulative DL Rescues Over Time area + curve chart.</summary>
    public class CumRescuedChart : FrameworkElement
    {
        public List<DateTime> RescuedTimes;
        public string RescuedLabel = "rescued";

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 100 || h < 80) return;

            double padL = 42, padR = 14, padB = 24, top = 18;
            double plotH = h - padB - top;
            if (RescuedTimes == null || RescuedTimes.Count == 0)
            {
                dc.DrawText(Palette.TextOf("—", 12, Palette.Muted, false), new Point(padL, top + 14));
                return;
            }

            int total = RescuedTimes.Count;
            long t0 = RescuedTimes[0].Ticks;
            long t1 = RescuedTimes[total - 1].Ticks;
            if (t1 == t0) t1 = t0 + 1;

            Func<long, double> X = t => padL + (w - padL - padR) * (t1 == t0 ? 0.5 : (double)(t - t0) / (t1 - t0));
            Func<double, double> Y = v => top + plotH * (1.0 - v / total);

            Pen gridPen = Palette.P(Palette.Line, 1);
            foreach (double f in new[] { 0.0, 0.5, 1.0 })
            {
                double y = Y(total * f);
                dc.DrawLine(gridPen, new Point(padL, y), new Point(w - padR, y));
                var ft = Palette.TextOf(Palette.FmtInt(total * f), 9.5, Palette.Muted, false);
                dc.DrawText(ft, new Point(padL - ft.Width - 6, y - ft.Height / 2));
            }

            int stride = Math.Max(1, total / 120);
            var pts = new List<Point>();
            for (int i = 0; i < total; i++)
            {
                if (i % stride == 0 || i == total - 1)
                    pts.Add(new Point(X(RescuedTimes[i].Ticks), Y(i + 1)));
            }

            Color cGrn = Palette.GreenBright;
            if (pts.Count > 1)
            {
                Draw.AreaUnder(dc, pts, Y(0), cGrn, (byte)(Palette.IsDark ? 41 : 31));
                Draw.SmoothLine(dc, pts, cGrn, 2.5);
            }
            if (pts.Count > 0)
            {
                Point last = pts[pts.Count - 1];
                dc.DrawEllipse(Palette.B(cGrn), Palette.P(Palette.Panel, 1.6), last, 3.8, 3.8);
            }

            var topR = Palette.TextOf("+" + Palette.FmtInt(total) + " " + RescuedLabel, 11, cGrn, true);
            dc.DrawText(topR, new Point(w - padR - topR.Width, 1));

            var d0 = Palette.TextOf(RescuedTimes[0].ToString("MM-dd"), 9.5, Palette.Muted, false);
            dc.DrawText(d0, new Point(padL, h - 16));
            var d1 = Palette.TextOf(RescuedTimes[total - 1].ToString("MM-dd"), 9.5, Palette.Muted, false);
            dc.DrawText(d1, new Point(w - padR - d1.Width, h - 16));
        }
    }

    /// <summary>Pareto chart — NG Cases by MarkPos + green cumulative % curve.</summary>
    public class ParetoChart : FrameworkElement
    {
        public List<MarkPosStat> Groups;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 100 || h < 80 || Groups == null || Groups.Count == 0) return;

            int total = Math.Max(1, Groups.Sum(g => g.Stat.VisionNg));
            int maxNg = Math.Max(1, Groups.Max(g => g.Stat.VisionNg));
            double padL = 36, padR = 38, padB = 30, top = 22;
            double plotH = h - padB - top;
            double step = (w - padL - padR) / Math.Max(Groups.Count, 1);
            double bw = Math.Min(38, step * 0.58);

            Pen gridPen = Palette.P(Palette.Line, 1);
            foreach (double f in new[] { 0.0, 0.5, 1.0 })
            {
                double y = top + plotH * (1.0 - f);
                dc.DrawLine(gridPen, new Point(padL, y), new Point(w - padR, y));
                var lf = Palette.TextOf(Palette.FmtInt(maxNg * f), 9.5, Palette.Muted, false);
                dc.DrawText(lf, new Point(padL - lf.Width - 5, y - lf.Height / 2));
                var rf = Palette.TextOf(Math.Round(f * 100) + "%", 9.5, Palette.Muted, false);
                dc.DrawText(rf, new Point(w - padR + 5, y - rf.Height / 2));
            }

            var cumPts = new List<Point>(Groups.Count);
            var cumFracs = new double[Groups.Count];
            int cum = 0;

            for (int i = 0; i < Groups.Count; i++)
            {
                MarkPosStat g = Groups[i];
                double cx = padL + step * i + step / 2.0;
                double bh = plotH * g.Stat.VisionNg / maxNg;
                Brush fill = Palette.B(i == 0 ? Palette.Red : Palette.Accent);
                if (g.Stat.VisionNg > 0)
                    Draw.RoundedTopBar(dc, fill, new Rect(cx - bw / 2, top + plotH - Math.Max(bh, 3), bw, Math.Max(bh, 3)), 5);

                if (g.Stat.VisionNg > 0)
                {
                    var vt = Palette.TextOf(Palette.FmtInt(g.Stat.VisionNg), 10, Palette.Text, true);
                    dc.DrawText(vt, new Point(cx - vt.Width / 2, top + plotH - Math.Max(bh, 3) - vt.Height - 2));
                }
                var lb = Palette.TextOf(g.ShortName, 9.5, Palette.Muted, false);
                dc.DrawText(lb, new Point(cx - lb.Width / 2, h - 20));

                cum += g.Stat.VisionNg;
                double frac = (double)cum / total;
                cumFracs[i] = frac;
                cumPts.Add(new Point(cx, top + plotH * (1.0 - frac)));
            }

            Color cGrn = Palette.GreenBright;
            Draw.SmoothLine(dc, cumPts, cGrn, 2.4);
            Pen ringPen = Palette.P(Palette.Panel, 1.5);
            for (int i = 0; i < cumPts.Count; i++)
            {
                Point p = cumPts[i];
                dc.DrawEllipse(Palette.B(cGrn), ringPen, p, 3.2, 3.2);
                bool show = i == 0 || i == cumPts.Count - 1 || Groups.Count <= 5 ||
                            (i > 0 && cumFracs[i - 1] < 0.8 && cumFracs[i] >= 0.8);
                if (show)
                {
                    var pt = Palette.TextOf(Math.Round(cumFracs[i] * 100) + "%", 9.5, cGrn, true);
                    double tw = pt.Width + 8;
                    double lx = Draw.Clamp(p.X, padL + tw / 2, w - padR - tw / 2);
                    double ly = Math.Max(10, p.Y - 12);
                    dc.DrawRoundedRectangle(Palette.B(Palette.Panel, 230), null,
                        new Rect(lx - tw / 2, ly - 8, tw, 14), 4, 4);
                    dc.DrawText(pt, new Point(lx - pt.Width / 2, ly - pt.Height / 2 - 1));
                }
            }
        }
    }

    /// <summary>Horizontal Deviation Box Plot by MarkPos (IQR box + red median + P95 whisker).</summary>
    public class BoxPlotChart : FrameworkElement
    {
        public List<MarkPosStat> Groups;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 120 || h < 80) return;
            if (Groups == null || Groups.Count == 0)
            {
                dc.DrawText(Palette.TextOf("—", 12, Palette.Muted, false), new Point(14, h / 2 - 8));
                return;
            }

            var all = new List<double>();
            foreach (MarkPosStat g in Groups) all.AddRange(g.Stat.Deviations);
            double cap = Math.Max(50.0, Statistics.Quantile(all, 0.98));

            double padL = 78, padR = 56, padB = 24, top = 10;
            double plotW = Math.Max(40, w - padL - padR);
            double step = (h - padB - top) / Math.Max(Groups.Count, 1);
            Func<double, double> X = v => padL + plotW * Math.Min(v, cap) / cap;

            Pen gridPen = Palette.P(Palette.Line, 1);
            double[] ticks = { 0, cap * 0.25, cap * 0.5, cap * 0.75, cap };
            for (int idx = 0; idx < ticks.Length; idx++)
            {
                double x = X(ticks[idx]);
                dc.DrawLine(gridPen, new Point(x, top), new Point(x, h - padB));
                if (idx % 2 == 0)
                {
                    var tl = Palette.TextOf(ticks[idx].ToString("0") + " px", 9.5, Palette.Muted, false);
                    dc.DrawText(tl, new Point(x - tl.Width / 2, h - 16));
                }
            }

            Pen whiskerPen = Palette.P(Palette.Accent, 1.8);
            Pen boxBorder = Palette.P(Palette.Accent, 1.4);
            Brush boxFill = Palette.B(Palette.Accent, (byte)(Palette.IsDark ? 72 : 51));
            Brush medBrush = Palette.B(Palette.Red);

            for (int i = 0; i < Groups.Count; i++)
            {
                MarkPosStat g = Groups[i];
                double y = top + step * i + step / 2.0;
                var nm = Palette.SemiTextOf(g.ShortName, 10, Palette.Ink2);
                dc.DrawText(nm, new Point(Math.Max(0, padL - nm.Width - 8), y - nm.Height / 2));

                List<double> d = g.Stat.Deviations;
                if (d == null || d.Count == 0) continue;

                double q1 = Statistics.Quantile(d, 0.25);
                double md = Statistics.Median(d);
                double q3 = Statistics.Quantile(d, 0.75);
                double p95 = Statistics.Quantile(d, 0.95);

                // Whisker Q1 -> P95
                dc.DrawLine(whiskerPen, new Point(X(q1), y), new Point(X(p95), y));
                dc.DrawLine(whiskerPen, new Point(X(p95), y - 4), new Point(X(p95), y + 4));

                // IQR box
                double bh = Math.Min(13, Math.Max(8, step * 0.48));
                double bx = X(q1);
                double bw = Math.Max(4, X(q3) - bx);
                double br = Math.Min(3.0, Math.Min(bw / 2.0, bh / 2.0));
                dc.DrawRoundedRectangle(boxFill, boxBorder, new Rect(bx, y - bh / 2, bw, bh), br, br);

                // Median tick
                dc.DrawRectangle(medBrush, null, new Rect(X(md) - 1.5, y - bh / 2 - 2, 3, bh + 4));

                // Right-margin median readout
                var ml = Palette.SemiTextOf(md.ToString("0.0") + " px", 9.5, Palette.Muted);
                dc.DrawText(ml, new Point(w - ml.Width - 4, y - ml.Height / 2));
            }
        }
    }

    /// <summary>9-bucket Vision Error Corrected by DL Histogram.</summary>
    public class DevHistChart : FrameworkElement
    {
        private static readonly double[] Edges = { 0, 2, 5, 10, 25, 50, 100, 150, 200, 1e9 };
        private static readonly string[] Labels = { "0–2", "2–5", "5–10", "10–25", "25–50", "50–100", "100–150", "150–200", ">200" };

        public List<double> Deviations;
        public string AxisTitle = "Correction distance Δ (px) →";

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 100 || h < 80) return;

            var counts = new int[Labels.Length];
            if (Deviations != null)
            {
                foreach (double d in Deviations)
                {
                    for (int i = 0; i < Labels.Length; i++)
                    {
                        if (d >= Edges[i] && d < Edges[i + 1]) { counts[i]++; break; }
                    }
                }
            }

            int mx = Math.Max(1, counts.Max());
            double padL = 10, padR = 10, padB = 34, top = 22;
            double plotH = h - padB - top;
            double step = (w - padL - padR) / counts.Length;
            double bw = Math.Min(36, step * 0.66);

            Pen gridPen = Palette.P(Palette.Line, 1);
            for (int g = 0; g <= 3; g++)
            {
                double y = top + plotH * g / 3.0;
                dc.DrawLine(gridPen, new Point(padL, y), new Point(w - padR, y));
            }

            for (int i = 0; i < counts.Length; i++)
            {
                double x = padL + step * i + (step - bw) / 2.0;
                double bh = plotH * counts[i] / mx;
                Color c = Edges[i] >= 100 ? Palette.Red : (Edges[i] >= 50 ? Palette.Amber : Palette.Accent);
                if (counts[i] > 0)
                {
                    double hBar = Math.Max(bh, 3);
                    Draw.RoundedTopBar(dc, Palette.B(c), new Rect(x, top + plotH - hBar, bw, hBar), 5);
                    var ct = Palette.TextOf(Palette.FmtInt(counts[i]), 10, Palette.Text, true);
                    dc.DrawText(ct, new Point(x + bw / 2 - ct.Width / 2, top + plotH - hBar - ct.Height - 2));
                }
                var lb = Palette.TextOf(Labels[i], 9.5, Palette.Muted, false);
                dc.DrawText(lb, new Point(x + bw / 2 - lb.Width / 2, h - 29));
            }

            var ax = Palette.TextOf(AxisTitle, 10, Palette.Muted, false);
            dc.DrawText(ax, new Point(w / 2 - ax.Width / 2, h - 14));
        }
    }

    /// <summary>Align Cam Score bins -&gt; Vision NG-Cell Rate bar chart.</summary>
    public class ScoreBinChart : FrameworkElement
    {
        public List<ScoreBin> Bins;
        public string EmptyText = "No joined Align score data";

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 100 || h < 80) return;

            bool anyData = Bins != null && Bins.Any(b => b.NgRate.HasValue);
            if (!anyData)
            {
                dc.DrawText(Palette.TextOf(EmptyText, 12, Palette.Muted, false), new Point(14, h / 2 - 8));
                return;
            }

            double mx = Math.Max(0.01, Bins.Max(b => b.NgRate ?? 0.0)) * 1.28;
            double padL = 12, padR = 12, padB = 34, top = 20;
            double plotH = h - padB - top;
            double step = (w - padL - padR) / Bins.Count;
            double bw = Math.Min(54, step * 0.56);

            Pen gridPen = Palette.P(Palette.Line, 1);
            foreach (double f in new[] { 0.0, 0.5, 1.0 })
            {
                double y = top + plotH * f;
                dc.DrawLine(gridPen, new Point(padL, y), new Point(w - padR, y));
            }

            for (int i = 0; i < Bins.Count; i++)
            {
                ScoreBin b = Bins[i];
                double x = padL + step * i + (step - bw) / 2.0;
                if (b.NgRate.HasValue)
                {
                    double bh = Math.Max(3, plotH * b.NgRate.Value / mx);
                    Color c = b.Label == "<0.90" ? Palette.Red : (b.Label == "0.90–.95" ? Palette.Amber : Palette.Accent);
                    Draw.RoundedTopBar(dc, Palette.B(c), new Rect(x, top + plotH - bh, bw, bh), 6);
                    var vt = Palette.TextOf(Palette.Pct2(b.NgRate.Value), 10.5, Palette.Text, true);
                    dc.DrawText(vt, new Point(x + bw / 2 - vt.Width / 2, top + plotH - bh - vt.Height - 2));
                }
                else
                {
                    var dash = Palette.SemiTextOf("—", 10, Palette.Muted);
                    dc.DrawText(dash, new Point(x + bw / 2 - dash.Width / 2, top + plotH - dash.Height - 3));
                }
                var lb = Palette.SemiTextOf(b.Label, 10, Palette.Ink2);
                dc.DrawText(lb, new Point(x + bw / 2 - lb.Width / 2, h - 29));
                var nt = Palette.TextOf("n=" + Palette.FmtInt(b.N), 9.5, Palette.Muted, false);
                dc.DrawText(nt, new Point(x + bw / 2 - nt.Width / 2, h - 15));
            }
        }
    }

    /// <summary>
    /// Clean horizontal bar with flat left edge and circular rounded right end
    /// (avoids WPF Border's elliptical tapering when CornerRadius exceeds half the height).
    /// </summary>
    public class HorizontalBarControl : FrameworkElement
    {
        public double Fraction;
        public Color FillColor = Palette.Accent;
        public Color? TrackColor;
        public double CornerRadius = 3.5;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w <= 0 || h <= 0) return;

            double r = Math.Min(CornerRadius, h / 2.0);
            Color trk = TrackColor.HasValue ? TrackColor.Value : Palette.Stage;
            Draw.RoundedRightBar(dc, Palette.B(trk), new Rect(0, 0, w, h), r);

            double f = Draw.Clamp(Fraction, 0.0, 1.0);
            if (f > 0)
            {
                double fw = Math.Min(w, Math.Max(2.0, w * f));
                Draw.RoundedRightBar(dc, Palette.B(FillColor), new Rect(0, 0, fw, h), r);
            }
        }
    }

    /// <summary>
    /// Center-anchored diverging horizontal bar (e.g. Pearson r in [-1, +1]):
    /// flat against the center axis and cleanly rounded only at the outer end.
    /// </summary>
    public class DivergingBarControl : FrameworkElement
    {
        public double? Value;
        public Color PositiveColor = Palette.Red;
        public Color NegativeColor = Palette.Green;
        public double CornerRadius = 3.5;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w <= 0 || h <= 0) return;

            double r = Math.Min(CornerRadius, Math.Min(w / 2.0, h / 2.0));
            dc.DrawRoundedRectangle(Palette.B(Palette.Stage), null, new Rect(0, 0, w, h), r, r);

            double mid = Math.Round(w / 2.0);
            if (Value.HasValue)
            {
                double v = Value.Value;
                double mag = Math.Min(1.0, Math.Abs(v));
                if (mag > 0)
                {
                    if (v < 0)
                    {
                        double bw = Math.Min(mid, Math.Max(2.0, mid * mag));
                        Draw.RoundedLeftBar(dc, Palette.B(NegativeColor), new Rect(mid - bw, 0, bw, h), r);
                    }
                    else
                    {
                        double rightSpace = Math.Max(0.0, w - mid);
                        double bw = Math.Min(rightSpace, Math.Max(2.0, rightSpace * mag));
                        Draw.RoundedRightBar(dc, Palette.B(PositiveColor), new Rect(mid, 0, bw, h), r);
                    }
                }
            }

            dc.DrawRectangle(Palette.B(Palette.LineStrong), null, new Rect(mid - 0.5, 0, 1, h));
        }
    }

    /// <summary>
    /// Schematic vector preview used when an overlay image is missing
    /// (both in Overview Largest DL tiles and Overlay No-Image card).
    /// </summary>
    public class VectorPreviewControl : FrameworkElement
    {
        public double MarkX, MarkY;
        public bool HasDl;
        public double DlX, DlY;
        public bool HasManual;
        public double ManualX, ManualY;
        public bool ShowLabels = true;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 40 || h < 40) return;

            // Dark technical grid background
            dc.DrawRectangle(Palette.B(Palette.C("#0F131E")), null, new Rect(0, 0, w, h));
            Pen gPen = Palette.P(Color.FromArgb(14, 255, 255, 255), 1);
            for (double gx = 18; gx < w; gx += 18) dc.DrawLine(gPen, new Point(gx, 0), new Point(gx, h));
            for (double gy = 18; gy < h; gy += 18) dc.DrawLine(gPen, new Point(0, gy), new Point(w, gy));

            var rawPts = new List<Tuple<string, double, double, Color>>();
            rawPts.Add(Tuple.Create("NG", MarkX, MarkY, Palette.C("#EF4444")));
            if (HasDl) rawPts.Add(Tuple.Create("DL", DlX, DlY, Palette.C("#2563EB")));
            if (HasManual) rawPts.Add(Tuple.Create("MAN", ManualX, ManualY, Palette.C("#111827")));

            double minX = rawPts.Min(p => p.Item2), maxX = rawPts.Max(p => p.Item2);
            double minY = rawPts.Min(p => p.Item3), maxY = rawPts.Max(p => p.Item3);
            double span = Math.Max(1.0, Math.Max(maxX - minX, maxY - minY));
            double cx = (minX + maxX) / 2.0, cy = (minY + maxY) / 2.0;
            double sc = Math.Min(w - 48, h - 42) / span;

            var mapped = new List<Tuple<string, Point, Color>>();
            foreach (var p in rawPts)
            {
                double mx = Draw.Clamp(w / 2.0 + (p.Item2 - cx) * sc, 16, w - 16);
                double my = Draw.Clamp(h / 2.0 + (p.Item3 - cy) * sc, 24, h - 14);
                mapped.Add(Tuple.Create(p.Item1, new Point(mx, my), p.Item4));
            }

            Pen shadowLine = Palette.P(Color.FromArgb(165, 0, 0, 0), 3.6);
            Pen dashLine = Palette.DashedPen(Colors.White, 1.8, 4, 3);
            for (int i = 1; i < mapped.Count; i++)
            {
                dc.DrawLine(shadowLine, mapped[0].Item2, mapped[i].Item2);
                dc.DrawLine(dashLine, mapped[0].Item2, mapped[i].Item2);
            }

            Pen whiteRing = Palette.P(Colors.White, 2.2);
            for (int i = 0; i < mapped.Count; i++)
            {
                Point pt = mapped[i].Item2;
                Color c = mapped[i].Item3;
                dc.DrawEllipse(Palette.B(c), whiteRing, pt, 6.5, 6.5);
                if (ShowLabels)
                {
                    var ft = Palette.TextOf(mapped[i].Item1, 9, Colors.White, true);
                    double lx = Draw.Clamp(pt.X + (i == 0 ? -ft.Width - 10 : 10), 4, w - ft.Width - 8);
                    double ly = Draw.Clamp(pt.Y - ft.Height / 2, 22, h - ft.Height - 4);
                    dc.DrawRoundedRectangle(Palette.B(c), null, new Rect(lx - 3, ly - 1, ft.Width + 6, ft.Height + 2), 4, 4);
                    dc.DrawText(ft, new Point(lx, ly));
                }
            }
        }
    }
}
