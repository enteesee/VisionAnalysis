using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using VisionDoctor.Models;
using VisionDoctor.Services;

namespace VisionDoctor.Controls
{
    /// <summary>Shared neon palette; MainWindow flips IsDark on theme change.</summary>
    public static class Neon
    {
        public static bool IsDark = true;
        public static Color Cyan { get { return IsDark ? C("#00E5FF") : C("#0090B3"); } }
        public static Color Magenta { get { return IsDark ? C("#FF2E88") : C("#D6006D"); } }
        public static Color Amber { get { return IsDark ? C("#FFC400") : C("#B97F16"); } }
        public static Color Lime { get { return IsDark ? C("#8DFF3A") : C("#3E8E1F"); } }
        public static Color Steel { get { return IsDark ? C("#3D5A73") : C("#9DB4C4"); } }
        public static Color Text { get { return IsDark ? C("#D9F6FF") : C("#14222C"); } }
        public static Color Muted { get { return IsDark ? C("#6E8CA3") : C("#5A7182"); } }
        public static Color Grid { get { return IsDark ? Color.FromArgb(28, 0, 229, 255) : Color.FromArgb(30, 20, 60, 90); } }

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
            var pen = new Pen(B(c), thickness);
            pen.Freeze();
            return pen;
        }
        public static FormattedText TextOf(string s, double size, Color color, bool bold)
        {
            var ft = new FormattedText(s, CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas"),
                    FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal,
                    FontStretches.Normal),
                size, B(color));
            return ft;
        }
    }

    internal static class Draw
    {
        public static void GlowLine(DrawingContext dc, IList<Point> points, Color color)
        {
            if (points.Count < 2) return;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(points[0], false, false);
                for (int i = 1; i < points.Count; i++) ctx.LineTo(points[i], true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(null, Neon.P(Color.FromArgb(60, color.R, color.G, color.B), 5), geo);
            dc.DrawGeometry(null, Neon.P(color, 2), geo);
        }

        public static void AreaUnder(DrawingContext dc, IList<Point> points, double baseY, Color color)
        {
            if (points.Count < 2) return;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(points[0].X, baseY), true, true);
                foreach (Point p in points) ctx.LineTo(p, true, false);
                ctx.LineTo(new Point(points[points.Count - 1].X, baseY), true, false);
            }
            geo.Freeze();
            var brush = new LinearGradientBrush(
                Color.FromArgb(70, color.R, color.G, color.B),
                Color.FromArgb(0, color.R, color.G, color.B), 90);
            dc.DrawGeometry(brush, null, geo);
        }
    }

    /// <summary>Daily trend: total bars + NG% magenta line + Manual% amber line.</summary>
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
                dc.DrawLine(Neon.P(Neon.Grid, 1), new Point(left, y), new Point(left + plotW, y));
                var label = Neon.TextOf((maxRate * i / 4).ToString("0") + "%", 10, Neon.Muted, false);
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
                dc.DrawRectangle(Neon.B(Neon.Steel, 150), Neon.P(Neon.Steel, 1),
                    new Rect(cx - barW / 2, top + plotH - barH, barW, barH));
                ngPoints.Add(new Point(cx, top + plotH - plotH * d.NgRate / maxRate));
                manPoints.Add(new Point(cx, top + plotH - plotH * d.ManualRate / maxRate));
                if (Data.Count <= 16 || i % 2 == 0)
                {
                    var label = Neon.TextOf(d.Date.ToString("MM-dd"), 9.5, Neon.Muted, false);
                    dc.DrawText(label, new Point(cx - label.Width / 2, top + plotH + 6));
                }
            }
            Draw.AreaUnder(dc, ngPoints, top + plotH, Neon.Magenta);
            Draw.GlowLine(dc, manPoints, Neon.Amber);
            Draw.GlowLine(dc, ngPoints, Neon.Magenta);
            foreach (Point p in ngPoints)
                dc.DrawEllipse(Neon.B(Neon.Magenta), null, p, 2.6, 2.6);

            DayStat last = Data[Data.Count - 1];
            var ngEnd = Neon.TextOf(NgLabel + " " + last.NgRate.ToString("0.0"), 10.5, Neon.Magenta, true);
            dc.DrawText(ngEnd, new Point(left + plotW + 6, ngPoints[ngPoints.Count - 1].Y - 7));
            var manEnd = Neon.TextOf(ManualLabel + " " + last.ManualRate.ToString("0.0"), 10.5, Neon.Amber, true);
            dc.DrawText(manEnd, new Point(left + plotW + 6, manPoints[manPoints.Count - 1].Y - 7));
        }
    }

    /// <summary>Vertical bars (hourly totals, deviation histogram).</summary>
    public class BarChart : FrameworkElement
    {
        public double[] Values;
        public string[] Labels;
        public Color BarColor = Neon.Steel;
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
                dc.DrawLine(Neon.P(Neon.Grid, 1), new Point(left, y), new Point(left + plotW, y));
            }
            double step = plotW / Values.Length;
            double barW = Math.Max(3, step * 0.62);
            for (int i = 0; i < Values.Length; i++)
            {
                double cx = left + step * i + step / 2;
                double barH = plotH * Values[i] / max;
                bool isPeak = HighlightPeak && i == peak;
                Color c = isPeak ? Neon.Magenta : BarColor;
                dc.DrawRectangle(Neon.B(c, isPeak ? (byte)220 : (byte)150), Neon.P(c, 1),
                    new Rect(cx - barW / 2, top + plotH - barH, barW, Math.Max(1, barH)));
                if (isPeak)
                {
                    var v = Neon.TextOf(Values[i].ToString("0"), 10.5, Neon.Magenta, true);
                    dc.DrawText(v, new Point(cx - v.Width / 2, top + plotH - barH - 16));
                }
                if (Labels != null && i < Labels.Length && Labels[i] != null)
                {
                    var label = Neon.TextOf(Labels[i], 9.5, Neon.Muted, false);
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
            double radius = size / 2 - 6;
            double inner = radius * 0.62;
            double angle = -90;
            foreach (DonutSlice s in Slices)
            {
                double sweep = 360.0 * s.Value / total;
                if (sweep > 0.4)
                    DrawSlice(dc, center, radius, inner, angle + 1, sweep - 2, s.Color);
                angle += sweep;
            }
            var ct = Neon.TextOf(CenterText, 15, Neon.Cyan, true);
            dc.DrawText(ct, new Point(center.X - ct.Width / 2, center.Y - ct.Height / 2));

            double lx = size + 26;
            double ly = Math.Max(8, h / 2 - Slices.Count * 13);
            foreach (DonutSlice s in Slices)
            {
                dc.DrawRectangle(Neon.B(s.Color), null, new Rect(lx, ly + 3, 9, 9));
                string text = s.Label + "  " + s.Value.ToString("0") +
                    " (" + (100.0 * s.Value / total).ToString("0.0") + "%)";
                var ft = Neon.TextOf(text, 11, Neon.Text, false);
                dc.DrawText(ft, new Point(lx + 16, ly));
                ly += 26;
            }
        }

        private static void DrawSlice(DrawingContext dc, Point center, double radius,
            double inner, double startDeg, double sweepDeg, Color color)
        {
            double a0 = startDeg * Math.PI / 180.0;
            double a1 = (startDeg + sweepDeg) * Math.PI / 180.0;
            var p0 = new Point(center.X + radius * Math.Cos(a0), center.Y + radius * Math.Sin(a0));
            var p1 = new Point(center.X + radius * Math.Cos(a1), center.Y + radius * Math.Sin(a1));
            var p2 = new Point(center.X + inner * Math.Cos(a1), center.Y + inner * Math.Sin(a1));
            var p3 = new Point(center.X + inner * Math.Cos(a0), center.Y + inner * Math.Sin(a0));
            bool large = sweepDeg > 180;
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(p0, true, true);
                ctx.ArcTo(p1, new Size(radius, radius), 0, large, SweepDirection.Clockwise, true, false);
                ctx.LineTo(p2, true, false);
                ctx.ArcTo(p3, new Size(inner, inner), 0, large, SweepDirection.Counterclockwise, true, false);
            }
            geo.Freeze();
            dc.DrawGeometry(Neon.B(color, 225), Neon.P(color, 1), geo);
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
            double rowH = Math.Min(44, (h - 8) / Steps.Count);
            double y = 4;
            foreach (DonutSlice s in Steps)
            {
                double barW = Math.Max(4, (w - 170) * s.Value / max);
                var label = Neon.TextOf(s.Label, 11, Neon.Text, false);
                dc.DrawText(label, new Point(0, y + 2));
                double barY = y + 18;
                dc.DrawRectangle(Neon.B(s.Color, 170), Neon.P(s.Color, 1),
                    new Rect(0, barY, barW, 13));
                string val = s.Value.ToString("0") + "  (" +
                    (100.0 * s.Value / max).ToString("0.0") + "%)";
                var vt = Neon.TextOf(val, 11, s.Color, true);
                dc.DrawText(vt, new Point(barW + 8, barY - 1));
                y += rowH;
            }
        }
    }

    /// <summary>Deviation scatter: ΔX/ΔY Mark→DL (cyan) and Mark→Manual (amber).</summary>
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
                dc.DrawEllipse(null, Neon.P(Neon.Grid, 1), center, ring * scale, ring * scale);
                var t = Neon.TextOf(ring.ToString("0"), 9, Neon.Muted, false);
                dc.DrawText(t, new Point(center.X + ring * scale + 3, center.Y - 6));
            }
            dc.DrawLine(Neon.P(Neon.Grid, 1), new Point(0, center.Y), new Point(w, center.Y));
            dc.DrawLine(Neon.P(Neon.Grid, 1), new Point(center.X, 0), new Point(center.X, h));
            foreach (Point p in DlPoints)
            {
                var pt = new Point(center.X + Clamp(p.X) * scale, center.Y + Clamp(p.Y) * scale);
                dc.DrawEllipse(Neon.B(Neon.Cyan, 170), null, pt, 2.2, 2.2);
            }
            foreach (Point p in ManualPoints)
            {
                var pt = new Point(center.X + Clamp(p.X) * scale, center.Y + Clamp(p.Y) * scale);
                dc.DrawRectangle(Neon.B(Neon.Amber, 210), null,
                    new Rect(pt.X - 2.4, pt.Y - 2.4, 4.8, 4.8));
            }
            dc.DrawEllipse(Neon.B(Neon.Magenta), null, center, 3, 3);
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
                var t = Neon.TextOf(hour.ToString("00"), 9.5, Neon.Muted, false);
                dc.DrawText(t, new Point(labelW + hour * cellW + cellW / 2 - t.Width / 2, 2));
            }
            for (int r = 0; r < Rows.Count; r++)
            {
                double y = top + r * cellH;
                var name = Neon.TextOf(Rows[r], 10.5, Neon.Text, false);
                dc.DrawText(name, new Point(0, y + cellH / 2 - name.Height / 2));
                for (int hour = 0; hour < 24; hour++)
                {
                    double pct = Percent[r, hour];
                    var rect = new Rect(labelW + hour * cellW + 1, y + 1,
                        Math.Max(2, cellW - 2), Math.Max(2, cellH - 2));
                    if (pct < 0)
                    {
                        dc.DrawRectangle(Neon.B(Neon.Steel, 36), null, rect);
                    }
                    else
                    {
                        double intensity = Math.Min(1, pct / 40.0);
                        Color c = Blend(Neon.Steel, Neon.Magenta, intensity);
                        dc.DrawRectangle(Neon.B(c, (byte)(70 + 185 * intensity)), null, rect);
                        if (cellW >= 26 && pct >= 1)
                        {
                            var t = Neon.TextOf(pct.ToString("0"), 9,
                                intensity > 0.45 ? Colors.White : Neon.Text, false);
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
        public Color LineColor = Neon.Cyan;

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
            Draw.GlowLine(dc, points, LineColor);
        }
    }
}
