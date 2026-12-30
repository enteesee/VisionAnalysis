using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using VisionDoctor.Models;
using VisionDoctor.Services;

namespace VisionDoctor.Controls
{
    /// <summary>
    /// Near-monochrome palette: ink/greys, ONE blue accent #2563EB,
    /// red only for Vision NG. No violet, amber or green fills anywhere.
    /// Legacy property names kept: Cyan = accent blue (DL), Magenta = NG red,
    /// Amber/Lime = neutral grey (legacy callers), Steel = light grey-blue bars.
    /// MainWindow flips IsDark on theme change; default is Light.
    /// </summary>
    public static class Palette
    {
        public static bool IsDark = false;
        public static Color Accent { get { return IsDark ? C("#5B8DEF") : C("#2563EB"); } }
        public static Color Cyan { get { return Accent; } }
        public static Color Magenta { get { return IsDark ? C("#F87171") : C("#DC2626"); } }
        public static Color Amber { get { return C("#8A8A96"); } }
        public static Color Lime { get { return IsDark ? C("#8E8E9C") : C("#71717E"); } }
        public static Color Steel { get { return IsDark ? C("#2E3444") : C("#D6DEEB"); } }
        public static Color Text { get { return IsDark ? C("#F4F4F6") : C("#17171C"); } }
        public static Color Muted { get { return IsDark ? C("#8E8E9C") : C("#71717E"); } }
        public static Color Grid { get { return IsDark ? Color.FromArgb(18, 255, 255, 255) : Color.FromArgb(16, 23, 23, 28); } }

        public static Color C(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }
        public static SolidColorBrush B(Color c) { return new SolidColorBrush(c); }
        public static SolidColorBrush B(Color c, byte alpha)
        {
            return new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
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
        public static FormattedText TextOf(string s, double size, Color color, bool bold)
        {
            var ft = new FormattedText(s, CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI, Malgun Gothic"),
                    FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal,
                    FontStretches.Normal),
                size, B(color));
            return ft;
        }
    }

    internal static class Draw
    {
        /// <summary>Smooth curve through points (Catmull-Rom to Bezier), round joins/caps.</summary>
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
                        var c1 = new Point(p1.X + (p2.X - p0.X) / 6.0,
                                           p1.Y + (p2.Y - p0.Y) / 6.0);
                        var c2 = new Point(p2.X - (p3.X - p1.X) / 6.0,
                                           p2.Y - (p3.Y - p1.Y) / 6.0);
                        ctx.BezierTo(c1, c2, p2, true, false);
                    }
                }
            }
            geo.Freeze();
            return geo;
        }

        public static void SmoothLine(DrawingContext dc, IList<Point> points, Color color,
            double thickness)
        {
            SmoothLine(dc, points, color, thickness, false);
        }

        public static void SmoothLine(DrawingContext dc, IList<Point> points, Color color,
            double thickness, bool dashed)
        {
            if (points.Count < 2) return;
            Pen pen = Palette.P(color, thickness);
            if (dashed)
            {
                // Pen from Palette.P is frozen; rebuild unfrozen for the dash.
                pen = new Pen(Palette.B(color), thickness)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round,
                    LineJoin = PenLineJoin.Round,
                    DashStyle = new DashStyle(new double[] { 1.2, 2.2 }, 0)
                };
                pen.Freeze();
            }
            dc.DrawGeometry(null, pen, SmoothPath(points));
        }

        /// <summary>Bar with rounded top corners, square bottom (sits on axis).</summary>
        public static void RoundedTopBar(DrawingContext dc, Brush brush, Rect rect, double radius)
        {
            if (rect.Height <= 0 || rect.Width <= 0) return;
            double r = Math.Min(radius, Math.Min(rect.Width / 2, rect.Height));
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(rect.Left, rect.Bottom), true, true);
                ctx.LineTo(new Point(rect.Left, rect.Top + r), true, false);
                ctx.ArcTo(new Point(rect.Left + r, rect.Top), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(rect.Right - r, rect.Top), true, false);
                ctx.ArcTo(new Point(rect.Right, rect.Top + r), new Size(r, r), 0,
                    false, SweepDirection.Clockwise, true, false);
                ctx.LineTo(new Point(rect.Right, rect.Bottom), true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(brush, null, geo);
        }

        public static void AreaUnder(DrawingContext dc, IList<Point> points, double baseY, Color color)
        {
            if (points.Count < 2) return;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(points[0].X, baseY), true, true);
                ctx.LineTo(points[0], true, false);
                // Replay the smooth curve segments under the line.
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
                        var c1 = new Point(p1.X + (p2.X - p0.X) / 6.0,
                                           p1.Y + (p2.Y - p0.Y) / 6.0);
                        var c2 = new Point(p2.X - (p3.X - p1.X) / 6.0,
                                           p2.Y - (p3.Y - p1.Y) / 6.0);
                        ctx.BezierTo(c1, c2, p2, true, false);
                    }
                }
                ctx.LineTo(new Point(points[points.Count - 1].X, baseY), true, false);
            }
            geo.Freeze();
            var brush = new LinearGradientBrush(
                Color.FromArgb(38, color.R, color.G, color.B),
                Color.FromArgb(0, color.R, color.G, color.B), 90);
            dc.DrawGeometry(brush, null, geo);
        }
    }

    /// <summary>Daily trend: soft blue-grey rounded bars + NG% red curve + Manual% grey dashed curve.</summary>
    public class TrendChart : FrameworkElement
    {
        public List<DayStat> Data;
        public string NgLabel = "NG %";
        public string ManualLabel = "Manual %";

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 60 || h < 60 || Data == null || Data.Count == 0) return;
            double left = 44, right = 64, top = 14, bottom = 26;
            double plotW = w - left - right, plotH = h - top - bottom;
            int maxTotal = 1;
            double maxRate = 10;
            foreach (DayStat d in Data)
            {
                if (d.Total > maxTotal) maxTotal = d.Total;
                if (d.NgRate > maxRate) maxRate = d.NgRate;
            }
            maxRate = Math.Ceiling(maxRate / 10) * 10;

            for (int i = 0; i <= 4; i++)
            {
                double y = top + plotH - plotH * i / 4;
                dc.DrawLine(Palette.P(Palette.Grid, 1), new Point(left, y), new Point(left + plotW, y));
                var label = Palette.TextOf((maxRate * i / 4).ToString("0") + "%", 10, Palette.Muted, false);
                dc.DrawText(label, new Point(left - label.Width - 6, y - label.Height / 2));
            }

            double step = plotW / Data.Count;
            double barW = Math.Max(3, step * 0.55);
            var ngPoints = new List<Point>();
            var manPoints = new List<Point>();
            for (int i = 0; i < Data.Count; i++)
            {
                DayStat d = Data[i];
                double cx = left + step * i + step / 2;
                double barH = plotH * d.Total / maxTotal;
                Draw.RoundedTopBar(dc, Palette.B(Palette.Steel),
                    new Rect(cx - barW / 2, top + plotH - barH, barW, barH), 5);
                ngPoints.Add(new Point(cx, top + plotH - plotH * d.NgRate / maxRate));
                manPoints.Add(new Point(cx, top + plotH - plotH * d.ManualRate / maxRate));
                if (i % 2 == 0 || i == Data.Count - 1)
                {
                    var label = Palette.TextOf(d.Date.ToString("dd/MM"), 9.5, Palette.Muted, false);
                    dc.DrawText(label, new Point(cx - label.Width / 2, top + plotH + 6));
                }
            }
            Draw.AreaUnder(dc, ngPoints, top + plotH, Palette.Magenta);
            Draw.SmoothLine(dc, manPoints, Palette.Muted, 2.2, true);
            Draw.SmoothLine(dc, ngPoints, Palette.Magenta, 2.5);
            foreach (Point p in ngPoints)
                dc.DrawEllipse(Palette.B(Palette.Magenta), null, p, 3, 3);

            DayStat last = Data[Data.Count - 1];
            var ngEnd = Palette.TextOf(NgLabel + " " + last.NgRate.ToString("0.0"), 10.5, Palette.Magenta, true);
            dc.DrawText(ngEnd, new Point(left + plotW + 6, ngPoints[ngPoints.Count - 1].Y - 7));
            var manEnd = Palette.TextOf(ManualLabel + " " + last.ManualRate.ToString("0.0"), 10.5, Palette.Muted, true);
            dc.DrawText(manEnd, new Point(left + plotW + 6, manPoints[manPoints.Count - 1].Y - 7));
        }
    }

    /// <summary>Vertical bars (hourly totals, deviation histogram).</summary>
    public class BarChart : FrameworkElement
    {
        public double[] Values;
        public string[] Labels;
        public Color BarColor = Palette.Steel;
        public bool HighlightPeak = true;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 60 || h < 60 || Values == null || Values.Length == 0) return;
            double left = 8, right = 8, top = 18, bottom = 24;
            double plotW = w - left - right, plotH = h - top - bottom;
            double max = 0;
            int peak = 0;
            for (int i = 0; i < Values.Length; i++)
                if (Values[i] > max) { max = Values[i]; peak = i; }
            if (max <= 0) max = 1;

            for (int i = 0; i <= 3; i++)
            {
                double y = top + plotH - plotH * i / 3;
                dc.DrawLine(Palette.P(Palette.Grid, 1), new Point(left, y), new Point(left + plotW, y));
            }
            double step = plotW / Values.Length;
            double barW = Math.Max(3, step * 0.62);
            for (int i = 0; i < Values.Length; i++)
            {
                double cx = left + step * i + step / 2;
                double barH = plotH * Values[i] / max;
                bool isPeak = HighlightPeak && i == peak;
                Color c = isPeak ? Palette.Accent : BarColor;
                Draw.RoundedTopBar(dc, Palette.B(c),
                    new Rect(cx - barW / 2, top + plotH - barH, barW, Math.Max(1, barH)), 5);
                if (isPeak)
                {
                    var v = Palette.TextOf(Values[i].ToString("0"), 10.5, Palette.Accent, true);
                    dc.DrawText(v, new Point(cx - v.Width / 2, top + plotH - barH - 16));
                }
                if (Labels != null && i < Labels.Length && Labels[i] != null)
                {
                    var label = Palette.TextOf(Labels[i], 9.5, Palette.Muted, false);
                    dc.DrawText(label, new Point(cx - label.Width / 2, top + plotH + 5));
                }
            }
        }
    }

    public class DonutSlice
    {
        public string Label;
        public double Value;
        public Color Color;
    }

    public class DonutChart : FrameworkElement
    {
        public List<DonutSlice> Slices;
        public string CenterText = "";
        public string CenterLabel = "";

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 60 || h < 60 || Slices == null) return;
            double total = 0;
            foreach (DonutSlice s in Slices) total += s.Value;
            if (total <= 0) total = 1;

            double size = Math.Min(w * 0.52, h - 16);
            var center = new Point(size / 2 + 8, h / 2);
            double ringRadius = size / 2 - 16;
            double ringThickness = Math.Max(14, size * 0.16);
            double angle = -90;
            foreach (DonutSlice s in Slices)
            {
                double sweep = 360.0 * s.Value / total;
                if (sweep > 0.4)
                    DrawArc(dc, center, ringRadius, ringThickness, angle, sweep, s.Color);
                angle += sweep;
            }
            var ct = Palette.TextOf(CenterText, 20, Palette.Text, true);
            double centerY = CenterLabel.Length > 0 ? center.Y - ct.Height / 2 - 7 : center.Y - ct.Height / 2;
            dc.DrawText(ct, new Point(center.X - ct.Width / 2, centerY));
            if (CenterLabel.Length > 0)
            {
                var cl = Palette.TextOf(CenterLabel, 10.5, Palette.Muted, false);
                dc.DrawText(cl, new Point(center.X - cl.Width / 2, centerY + ct.Height + 1));
            }

            double lx = size + 26;
            double ly = Math.Max(8, h / 2 - Slices.Count * 13);
            foreach (DonutSlice s in Slices)
            {
                dc.DrawRoundedRectangle(Palette.B(s.Color), null,
                    new Rect(lx, ly + 3, 10, 10), 3, 3);
                string text = s.Label + "  " + s.Value.ToString("0") +
                    " (" + (100.0 * s.Value / total).ToString("0.0") + "%)";
                var ft = Palette.TextOf(text, 11, Palette.Text, false);
                dc.DrawText(ft, new Point(lx + 16, ly));
                ly += 26;
            }
        }

        /// <summary>Donut segment as a stroked arc with round caps and a small gap.</summary>
        private static void DrawArc(DrawingContext dc, Point center, double radius,
            double thickness, double startDeg, double sweepDeg, Color color)
        {
            // Shrink each segment a touch so round caps leave a clean gap.
            double gapDeg = Math.Min(3.0, sweepDeg * 0.25);
            double a0 = (startDeg + gapDeg / 2) * Math.PI / 180.0;
            double a1 = (startDeg + sweepDeg - gapDeg / 2) * Math.PI / 180.0;
            var p0 = new Point(center.X + radius * Math.Cos(a0), center.Y + radius * Math.Sin(a0));
            var p1 = new Point(center.X + radius * Math.Cos(a1), center.Y + radius * Math.Sin(a1));
            bool large = (a1 - a0) > Math.PI;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(p0, false, false);
                ctx.ArcTo(p1, new Size(radius, radius), 0, large,
                    SweepDirection.Clockwise, true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(null, Palette.P(color, thickness), geo);
        }
    }

    /// <summary>Handling funnel as stacked horizontal bars with counts.</summary>
    public class FunnelControl : FrameworkElement
    {
        public List<DonutSlice> Steps; // Label + Value + Color, widest first

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 80 || h < 60 || Steps == null || Steps.Count == 0) return;
            double max = Steps[0].Value <= 0 ? 1 : Steps[0].Value;
            double rowH = Math.Min(52, (h - 8) / Steps.Count);
            double y = 4;
            foreach (DonutSlice s in Steps)
            {
                var label = Palette.TextOf(s.Label, 12.5, Palette.Text, false);
                dc.DrawText(label, new Point(0, y));
                string pct = (100.0 * s.Value / max).ToString("0.0") + "%";
                var pt = Palette.TextOf(pct, 11, Palette.Muted, false);
                dc.DrawText(pt, new Point(w - pt.Width, y + 1.5));
                var vt = Palette.TextOf(s.Value.ToString("N0"), 13, Palette.Text, true);
                dc.DrawText(vt, new Point(w - pt.Width - vt.Width - 8, y));
                double barY = y + 22;
                double barH = 10;
                // Pill track + pill fill (fully rounded ends).
                dc.DrawRoundedRectangle(Palette.B(Palette.Steel, 70), null,
                    new Rect(0, barY, w, barH), barH / 2, barH / 2);
                double fillW = w * s.Value / max;
                if (fillW > 0)
                {
                    fillW = Math.Max(barH, fillW);
                    dc.DrawRoundedRectangle(Palette.B(s.Color), null,
                        new Rect(0, barY, fillW, barH), barH / 2, barH / 2);
                }
                y += rowH;
            }
        }
    }

    /// <summary>Deviation scatter: ΔX/ΔY Mark→DL (blue dots) and Mark→Manual (grey squares).</summary>
    public class ScatterChart : FrameworkElement
    {
        public List<Point> DlPoints = new List<Point>();
        public List<Point> ManualPoints = new List<Point>();

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 80 || h < 80) return;
            double scale = Math.Min(w, h) / 2.0 / 70.0; // ±70 px view
            var center = new Point(w / 2, h / 2);
            foreach (double ring in new[] { 10.0, 25.0, 50.0 })
            {
                dc.DrawEllipse(null, Palette.P(Palette.Grid, 1), center, ring * scale, ring * scale);
                var t = Palette.TextOf(ring.ToString("0"), 9, Palette.Muted, false);
                dc.DrawText(t, new Point(center.X + ring * scale + 3, center.Y - 6));
            }
            dc.DrawLine(Palette.P(Palette.Grid, 1), new Point(0, center.Y), new Point(w, center.Y));
            dc.DrawLine(Palette.P(Palette.Grid, 1), new Point(center.X, 0), new Point(center.X, h));
            foreach (Point p in DlPoints)
            {
                var pt = new Point(center.X + Clamp(p.X) * scale, center.Y + Clamp(p.Y) * scale);
                dc.DrawEllipse(Palette.B(Palette.Cyan, 200), null, pt, 2.6, 2.6);
            }
            foreach (Point p in ManualPoints)
            {
                var pt = new Point(center.X + Clamp(p.X) * scale, center.Y + Clamp(p.Y) * scale);
                dc.DrawRoundedRectangle(Palette.B(Palette.Muted, 220), null,
                    new Rect(pt.X - 2.6, pt.Y - 2.6, 5.2, 5.2), 1.6, 1.6);
            }
            dc.DrawEllipse(Palette.B(Palette.Magenta), null, center, 3, 3);
        }

        private static double Clamp(double v)
        {
            return Math.Max(-70, Math.Min(70, v));
        }
    }

    /// <summary>NG% heatmap: equipment rows × 24 hours.</summary>
    public class HeatmapControl : FrameworkElement
    {
        public List<string> Rows = new List<string>();
        public double[,] Percent; // [row, hour], -1 = no data

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 120 || h < 60 || Rows.Count == 0 || Percent == null) return;
            double labelW = 92, top = 20;
            double cellW = (w - labelW - 6) / 24.0;
            double cellH = Math.Min(30, (h - top - 4) / Rows.Count);
            for (int hour = 0; hour < 24; hour += 2)
            {
                var t = Palette.TextOf(hour.ToString("00"), 9.5, Palette.Muted, false);
                dc.DrawText(t, new Point(labelW + hour * cellW + cellW / 2 - t.Width / 2, 2));
            }
            for (int r = 0; r < Rows.Count; r++)
            {
                double y = top + r * cellH;
                var name = Palette.TextOf(Rows[r], 10.5, Palette.Text, false);
                dc.DrawText(name, new Point(0, y + cellH / 2 - name.Height / 2));
                for (int hour = 0; hour < 24; hour++)
                {
                    double pct = Percent[r, hour];
                    var rect = new Rect(labelW + hour * cellW + 1, y + 1,
                        Math.Max(2, cellW - 2), Math.Max(2, cellH - 2));
                    if (pct < 0)
                    {
                        dc.DrawRoundedRectangle(Palette.B(Palette.Steel, 45), null, rect, 4, 4);
                    }
                    else
                    {
                        double intensity = Math.Min(1, pct / 40.0);
                        Color c = Blend(Palette.Steel, Palette.Magenta, intensity);
                        dc.DrawRoundedRectangle(
                            Palette.B(c, (byte)(80 + 175 * intensity)), null, rect, 4, 4);
                        if (cellW >= 26 && pct >= 1)
                        {
                            var t = Palette.TextOf(pct.ToString("0"), 9,
                                intensity > 0.45 ? Colors.White : Palette.Text, false);
                            dc.DrawText(t, new Point(rect.X + rect.Width / 2 - t.Width / 2,
                                rect.Y + rect.Height / 2 - t.Height / 2));
                        }
                    }
                }
            }
        }

        private static Color Blend(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }
    }

    /// <summary>Tiny KPI sparkline.</summary>
    public class Sparkline : FrameworkElement
    {
        public double[] Values;
        public Color LineColor = Palette.Cyan;

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth, h = ActualHeight;
            if (w < 30 || h < 12 || Values == null || Values.Length < 2) return;
            double min = double.MaxValue, max = double.MinValue;
            foreach (double v in Values)
            {
                if (v < min) min = v;
                if (v > max) max = v;
            }
            if (max - min < 0.001) { max += 0.5; min -= 0.5; }
            var points = new List<Point>();
            for (int i = 0; i < Values.Length; i++)
            {
                double x = 2 + (w - 4) * i / (Values.Length - 1);
                double y = 2 + (h - 4) * (1 - (Values[i] - min) / (max - min));
                points.Add(new Point(x, y));
            }
            Draw.AreaUnder(dc, points, h - 1, LineColor);
            Draw.SmoothLine(dc, points, LineColor, 2);
        }
    }
}
