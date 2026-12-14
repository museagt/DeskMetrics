using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace DeskMetrics
{
    /// <summary>
    /// Windows Resource Monitor style animated mini vertical level icon.
    /// </summary>
    public class MiniMeterIcon : FrameworkElement
    {
        private static readonly Brush DarkBgBrush = CreateFrozenBrush(0x0B, 0x13, 0x10);
        private static readonly Brush LightBgBrush = CreateFrozenBrush(0x1E, 0x24, 0x2B);
        private static readonly Pen DarkBorderPen = CreateFrozenPen(0x33, 0x41, 0x55, 1.0);
        private static readonly Pen LightBorderPen = CreateFrozenPen(0x94, 0xA3, 0xB8, 1.0);

        private static readonly Brush GreenLitBrush = CreateFrozenBrush(0x22, 0xE5, 0x5A);
        private static readonly Brush GreenDimBrush = CreateFrozenBrushArgb(65, 0x22, 0xE5, 0x5A);
        private static readonly Brush BlueLitBrush = CreateFrozenBrush(0x38, 0xBD, 0xF8);
        private static readonly Brush BlueDimBrush = CreateFrozenBrushArgb(65, 0x38, 0xBD, 0xF8);

        private int lastLitCount = -1;
        private bool lastIsGreen = true;
        private bool lastLightTheme;

        public MiniMeterIcon()
        {
            Width = 12;
            Height = 12;
            SnapsToDevicePixels = true;
        }

        public void Update(double pct, Color color, bool lightTheme)
        {
            if (double.IsNaN(pct) || double.IsInfinity(pct)) pct = 0;
            if (pct < 0) pct = 0;
            if (pct > 100) pct = 100;

            int lit = (int)Math.Ceiling((pct / 100.0) * 4.0);
            if (pct > 0.5 && lit == 0) lit = 1;
            bool isGreen = color.G > color.B;

            if (lit == lastLitCount && isGreen == lastIsGreen && lightTheme == lastLightTheme)
            {
                return;
            }

            lastLitCount = lit;
            lastIsGreen = isGreen;
            lastLightTheme = lightTheme;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth > 0 ? ActualWidth : 12;
            double h = ActualHeight > 0 ? ActualHeight : 12;

            dc.DrawRectangle(
                lastLightTheme ? LightBgBrush : DarkBgBrush,
                lastLightTheme ? LightBorderPen : DarkBorderPen,
                new Rect(0.5, 0.5, w - 1.0, h - 1.0));

            int segments = 4;
            double innerLeft = 2.0;
            double innerWidth = Math.Max(2.0, w - 4.0);
            double innerBottom = h - 2.0;
            double segHeight = 1.6;
            double gap = 0.6;

            Brush litBrush = lastIsGreen ? GreenLitBrush : BlueLitBrush;
            Brush dimBrush = lastIsGreen ? GreenDimBrush : BlueDimBrush;
            int litCount = lastLitCount < 0 ? 0 : lastLitCount;

            for (int i = 0; i < segments; i++)
            {
                double y = innerBottom - (i + 1) * segHeight - i * gap;
                dc.DrawRectangle(i < litCount ? litBrush : dimBrush, null,
                    new Rect(innerLeft, y, innerWidth, segHeight));
            }
        }

        private static Brush CreateFrozenBrush(byte r, byte g, byte b)
        {
            var bsh = new SolidColorBrush(Color.FromRgb(r, g, b));
            bsh.Freeze();
            return bsh;
        }

        private static Brush CreateFrozenBrushArgb(byte a, byte r, byte g, byte b)
        {
            var bsh = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            bsh.Freeze();
            return bsh;
        }

        private static Pen CreateFrozenPen(byte r, byte g, byte b, double thickness)
        {
            var p = new Pen(CreateFrozenBrush(r, g, b), thickness);
            p.Freeze();
            return p;
        }
    }

    /// <summary>
    /// Windows Resource Monitor style dual-line oscilloscope graph with grid and dynamic ceiling label.
    /// </summary>
    public class ResourceGraphControl : FrameworkElement
    {
        private static readonly Brush DarkBgBrush = CreateFrozenBrush(0x07, 0x10, 0x0C);
        private static readonly Brush LightBgBrush = CreateFrozenBrush(0x0E, 0x18, 0x13);
        private static readonly Pen DarkBorderPen = CreateFrozenPen(0x27, 0x35, 0x45, 1.0);
        private static readonly Pen LightBorderPen = CreateFrozenPen(0xCB, 0xD5, 0xE1, 1.0);
        private static readonly Pen DarkGridPen = CreateFrozenPenArgb(75, 0x16, 0x65, 0x34, 0.7);
        private static readonly Pen LightGridPen = CreateFrozenPenArgb(90, 0x22, 0x8B, 0x45, 0.7);
        private static readonly Pen PrimaryLinePen = CreateFrozenPen(0x22, 0xE5, 0x5A, 1.35);
        private static readonly Brush PrimaryAreaBrush = CreateFrozenBrushArgb(95, 0x22, 0xC5, 0x5E);
        private static readonly Pen SecondaryLinePen = CreateFrozenPen(0x38, 0xBD, 0xF8, 1.35);
        private static readonly Brush CeilingTextBrush = CreateFrozenBrushArgb(205, 0xD1, 0xFA, 0xE5);
        private static readonly Typeface CeilingTypeface = new Typeface("Segoe UI");

        private List<double> primaryValues = new List<double>();
        private List<double> secondaryValues = new List<double>();
        private string ceilingText = "100%";
        private bool isLightTheme;

        public ResourceGraphControl()
        {
            Height = 36;
            SnapsToDevicePixels = true;
            ClipToBounds = true;
        }

        public void Update(List<double> primary, List<double> secondary, string ceilingLabel, bool lightTheme)
        {
            primaryValues = primary ?? new List<double>();
            secondaryValues = secondary ?? new List<double>();
            ceilingText = ceilingLabel ?? string.Empty;
            isLightTheme = lightTheme;
            if (Visibility == Visibility.Visible)
            {
                InvalidateVisual();
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 4 || h <= 4) return;

            dc.DrawRectangle(
                isLightTheme ? LightBgBrush : DarkBgBrush,
                isLightTheme ? LightBorderPen : DarkBorderPen,
                new Rect(0.5, 0.5, w - 1.0, h - 1.0));

            Pen gridPen = isLightTheme ? LightGridPen : DarkGridPen;
            int hSteps = 3;
            for (int i = 1; i < hSteps; i++)
            {
                double y = (h / hSteps) * i;
                dc.DrawLine(gridPen, new Point(1, y), new Point(w - 1, y));
            }
            int vStepPx = 18;
            for (double x = vStepPx; x < w - 2; x += vStepPx)
            {
                dc.DrawLine(gridPen, new Point(x, 1), new Point(x, h - 1));
            }

            if (primaryValues.Count >= 2)
            {
                DrawSeries(dc, w, h, primaryValues, PrimaryLinePen, PrimaryAreaBrush);
            }

            if (secondaryValues.Count >= 2)
            {
                DrawSeries(dc, w, h, secondaryValues, SecondaryLinePen, null);
            }

            if (!string.IsNullOrEmpty(ceilingText))
            {
                double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
                var ft = new FormattedText(
                    ceilingText,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    CeilingTypeface,
                    9.5,
                    CeilingTextBrush,
                    dpi);
                double tx = Math.Max(3.0, w - ft.Width - 4.0);
                dc.DrawText(ft, new Point(tx, 1.5));
            }
        }

        private static void DrawSeries(DrawingContext dc, double w, double h, List<double> vals,
            Pen linePen, Brush areaBrush)
        {
            int count = vals.Count;
            if (count < 2) return;

            double innerW = Math.Max(1.0, w - 2.0);
            double innerH = Math.Max(1.0, h - 4.0);
            double bottomY = h - 2.0;

            var lineGeo = new StreamGeometry();
            using (StreamGeometryContext ctx = lineGeo.Open())
            {
                for (int i = 0; i < count; i++)
                {
                    double x = 1.0 + (i / (double)(count - 1)) * innerW;
                    double pct = vals[i];
                    if (double.IsNaN(pct) || double.IsInfinity(pct)) pct = 0;
                    if (pct < 0) pct = 0;
                    if (pct > 100) pct = 100;
                    double y = bottomY - (pct / 100.0) * innerH;

                    if (i == 0) ctx.BeginFigure(new Point(x, y), false, false);
                    else ctx.LineTo(new Point(x, y), true, false);
                }
            }
            lineGeo.Freeze();

            if (areaBrush != null)
            {
                var areaGeo = new StreamGeometry();
                using (StreamGeometryContext ctx = areaGeo.Open())
                {
                    ctx.BeginFigure(new Point(1.0, bottomY), true, true);
                    for (int i = 0; i < count; i++)
                    {
                        double x = 1.0 + (i / (double)(count - 1)) * innerW;
                        double pct = vals[i];
                        if (double.IsNaN(pct) || double.IsInfinity(pct)) pct = 0;
                        if (pct < 0) pct = 0;
                        if (pct > 100) pct = 100;
                        double y = bottomY - (pct / 100.0) * innerH;
                        ctx.LineTo(new Point(x, y), true, false);
                    }
                    ctx.LineTo(new Point(1.0 + innerW, bottomY), true, false);
                }
                areaGeo.Freeze();
                dc.DrawGeometry(areaBrush, null, areaGeo);
            }

            dc.DrawGeometry(null, linePen, lineGeo);
        }

        private static Brush CreateFrozenBrush(byte r, byte g, byte b)
        {
            var bsh = new SolidColorBrush(Color.FromRgb(r, g, b));
            bsh.Freeze();
            return bsh;
        }

        private static Brush CreateFrozenBrushArgb(byte a, byte r, byte g, byte b)
        {
            var bsh = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            bsh.Freeze();
            return bsh;
        }

        private static Pen CreateFrozenPen(byte r, byte g, byte b, double thickness)
        {
            var p = new Pen(CreateFrozenBrush(r, g, b), thickness);
            p.Freeze();
            return p;
        }

        private static Pen CreateFrozenPenArgb(byte a, byte r, byte g, byte b, double thickness)
        {
            var p = new Pen(CreateFrozenBrushArgb(a, r, g, b), thickness);
            p.Freeze();
            return p;
        }
    }
}
