using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using OpenTK.Mathematics;
using PNMeshView.Models;

namespace PNMeshView.Views;

/// <summary>
/// Panel that renders the 2D cross-section contour using Avalonia's drawing system.
/// Shows line segments projected onto the cutting plane with a light blue background and orange grid.
/// Supports distance measurement by clicking two points.
/// </summary>
public class CrossSectionPanel : Control
{
    private CrossSectionResult? _crossSection;

    // Measurement state
    private Vector2? _measurePoint1; // Model-space coordinates
    private Vector2? _measurePoint2; // Model-space coordinates

    // Cached transform values (updated during Render)
    private double _currentScale;
    private double _currentOffsetX;
    private double _currentOffsetY;
    private bool _transformValid;

    public CrossSectionResult? CrossSection
    {
        get => _crossSection;
        set
        {
            _crossSection = value;
            // Reset measurement when cross-section changes
            _measurePoint1 = null;
            _measurePoint2 = null;
            _transformValid = false;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        double w = bounds.Width;
        double h = bounds.Height;

        // Background
        context.DrawRectangle(
            new SolidColorBrush(Color.FromRgb(30, 30, 35)),
            null,
            new Rect(0, 0, w, h));

        if (_crossSection == null || _crossSection.Segments.Count == 0)
        {
            // Draw "No cross-section" text
            var typeface = new Typeface("Inter", FontStyle.Normal, FontWeight.Normal);
            var text = new FormattedText(
                "Draw a line on the 3D viewport to create a cross-section",
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                13,
                new SolidColorBrush(Color.FromArgb(128, 200, 200, 200)));

            context.DrawText(text, new Point(
                (w - text.Width) / 2,
                (h - text.Height) / 2));
            return;
        }

        // Compute scale to fit the cross-section in the panel
        var csMin = _crossSection.BoundsMin;
        var csMax = _crossSection.BoundsMax;
        float csWidth = csMax.X - csMin.X;
        float csHeight = csMax.Y - csMin.Y;

        if (csWidth < 1e-6f) csWidth = 1f;
        if (csHeight < 1e-6f) csHeight = 1f;

        double padding = 30;
        double availW = w - 2 * padding;
        double availH = h - 2 * padding;

        double scaleX = availW / csWidth;
        double scaleY = availH / csHeight;
        double scale = Math.Min(scaleX, scaleY);

        // Center offset
        double offsetX = padding + (availW - csWidth * scale) / 2 - csMin.X * scale;
        double offsetY = padding + (availH - csHeight * scale) / 2 - csMin.Y * scale;

        // Cache transform for hit-testing
        _currentScale = scale;
        _currentOffsetX = offsetX;
        _currentOffsetY = offsetY;
        _transformValid = true;

        // Draw background grid (light blue with orange grid)
        double gridStep = ComputeGridStep(csWidth, csHeight, scale);

        // Draw light blue background for the cross-section area
        double bgLeft = offsetX + csMin.X * scale - 10;
        double bgTop = offsetY + csMin.Y * scale - 10;
        double bgWidth = csWidth * scale + 20;
        double bgHeight = csHeight * scale + 20;
        context.DrawRectangle(
            new SolidColorBrush(Color.FromArgb(200, 140, 200, 255)),
            null,
            new Rect(bgLeft, bgTop, bgWidth, bgHeight));

        // Draw grid lines
        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(100, 255, 140, 60)), 0.5);
        if (gridStep > 2)
        {
            // Vertical grid lines
            double startX = Math.Floor((csMin.X) / (gridStep / scale)) * (gridStep / scale);
            for (double gx = startX; gx <= csMax.X; gx += gridStep / scale)
            {
                double sx = offsetX + gx * scale;
                if (sx >= bgLeft && sx <= bgLeft + bgWidth)
                    context.DrawLine(gridPen, new Point(sx, bgTop), new Point(sx, bgTop + bgHeight));
            }

            // Horizontal grid lines
            double startY = Math.Floor((csMin.Y) / (gridStep / scale)) * (gridStep / scale);
            for (double gy = startY; gy <= csMax.Y; gy += gridStep / scale)
            {
                double sy = offsetY + gy * scale;
                if (sy >= bgTop && sy <= bgTop + bgHeight)
                    context.DrawLine(gridPen, new Point(bgLeft, sy), new Point(bgLeft + bgWidth, sy));
            }
        }

        // Draw cross-section contour
        var contourPen = new Pen(new SolidColorBrush(Color.FromRgb(20, 40, 60)), 2);

        foreach (var (a, b) in _crossSection.Segments)
        {
            double ax = offsetX + a.X * scale;
            double ay = offsetY + a.Y * scale;
            double bx = offsetX + b.X * scale;
            double by = offsetY + b.Y * scale;

            context.DrawLine(contourPen, new Point(ax, ay), new Point(bx, by));
        }

        // ========== Draw measurement overlay ==========
        DrawMeasurement(context, scale, offsetX, offsetY);
    }

    /// <summary>
    /// Draw measurement points, connecting line, and distance label.
    /// </summary>
    private void DrawMeasurement(DrawingContext context, double scale, double offsetX, double offsetY)
    {
        if (_measurePoint1 == null) return;

        var p1 = _measurePoint1.Value;
        double p1ScreenX = offsetX + p1.X * scale;
        double p1ScreenY = offsetY + p1.Y * scale;

        // Draw point 1 — green circle with crosshair
        DrawMeasurePoint(context, p1ScreenX, p1ScreenY, Color.FromRgb(76, 175, 80), "1");

        if (_measurePoint2 == null)
        {
            // Draw hint text
            var typeface = new Typeface("Inter", FontStyle.Normal, FontWeight.Normal);
            var hintText = new FormattedText(
                "Click another point to measure distance",
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                11,
                new SolidColorBrush(Color.FromArgb(180, 76, 175, 80)));
            context.DrawText(hintText, new Point(8, Bounds.Height - 22));
            return;
        }

        var p2 = _measurePoint2.Value;
        double p2ScreenX = offsetX + p2.X * scale;
        double p2ScreenY = offsetY + p2.Y * scale;

        // Draw point 2 — red circle with crosshair
        DrawMeasurePoint(context, p2ScreenX, p2ScreenY, Color.FromRgb(244, 67, 54), "2");

        // Draw dashed connecting line
        var dashPen = new Pen(
            new SolidColorBrush(Color.FromArgb(220, 255, 215, 0)),
            1.5)
        {
            DashStyle = new DashStyle(new double[] { 6, 4 }, 0)
        };
        context.DrawLine(dashPen, new Point(p1ScreenX, p1ScreenY), new Point(p2ScreenX, p2ScreenY));

        // Compute distance in model space
        float dx = p2.X - p1.X;
        float dy = p2.Y - p1.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);

        // Draw distance label at midpoint
        double midX = (p1ScreenX + p2ScreenX) / 2;
        double midY = (p1ScreenY + p2ScreenY) / 2;

        string distText = distance >= 1.0
            ? $"{distance:F2} mm"
            : $"{distance:F4} mm";

        var labelTypeface = new Typeface("Inter", FontStyle.Normal, FontWeight.Bold);
        var labelFormattedText = new FormattedText(
            distText,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            labelTypeface,
            13,
            new SolidColorBrush(Color.FromRgb(255, 255, 255)));

        // Draw label background
        double labelPadH = 8;
        double labelPadV = 4;
        double labelW = labelFormattedText.Width + labelPadH * 2;
        double labelH = labelFormattedText.Height + labelPadV * 2;
        double labelX = midX - labelW / 2;
        double labelY = midY - labelH - 8; // Offset above the line

        // Ensure the label stays within bounds
        if (labelX < 4) labelX = 4;
        if (labelY < 4) labelY = midY + 8;
        if (labelX + labelW > Bounds.Width - 4) labelX = Bounds.Width - labelW - 4;

        context.DrawRectangle(
            new SolidColorBrush(Color.FromArgb(220, 40, 40, 50)),
            new Pen(new SolidColorBrush(Color.FromArgb(180, 255, 215, 0)), 1),
            new Rect(labelX, labelY, labelW, labelH),
            4, 4);

        context.DrawText(labelFormattedText, new Point(labelX + labelPadH, labelY + labelPadV));

        // Draw coordinate info at bottom
        var infoTypeface = new Typeface("Inter", FontStyle.Normal, FontWeight.Normal);
        string coordInfo = $"P1: ({p1.X:F2}, {p1.Y:F2})  P2: ({p2.X:F2}, {p2.Y:F2})  Δ: ({dx:F2}, {dy:F2})";
        var coordText = new FormattedText(
            coordInfo,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            infoTypeface,
            11,
            new SolidColorBrush(Color.FromArgb(160, 200, 200, 200)));
        context.DrawText(coordText, new Point(8, Bounds.Height - 22));
    }

    /// <summary>
    /// Draw a measurement point marker (circle + label).
    /// </summary>
    private static void DrawMeasurePoint(DrawingContext context, double x, double y, Color color, string label)
    {
        double radius = 6;
        var fillBrush = new SolidColorBrush(Color.FromArgb(180, color.R, color.G, color.B));
        var outlinePen = new Pen(new SolidColorBrush(Color.FromRgb(255, 255, 255)), 1.5);

        // Outer circle
        context.DrawEllipse(fillBrush, outlinePen, new Point(x, y), radius, radius);

        // Inner dot
        context.DrawEllipse(
            new SolidColorBrush(Color.FromRgb(255, 255, 255)),
            null,
            new Point(x, y), 2, 2);

        // Crosshair lines
        var crossPen = new Pen(new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)), 0.8);
        context.DrawLine(crossPen, new Point(x - radius - 3, y), new Point(x - radius + 1, y));
        context.DrawLine(crossPen, new Point(x + radius - 1, y), new Point(x + radius + 3, y));
        context.DrawLine(crossPen, new Point(x, y - radius - 3), new Point(x, y - radius + 1));
        context.DrawLine(crossPen, new Point(x, y + radius - 1), new Point(x, y + radius + 3));

        // Label (point number)
        var typeface = new Typeface("Inter", FontStyle.Normal, FontWeight.Bold);
        var text = new FormattedText(
            label,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            10,
            new SolidColorBrush(Color.FromRgb(255, 255, 255)));
        context.DrawText(text, new Point(x + radius + 4, y - text.Height / 2));
    }

    /// <summary>
    /// Handle pointer clicks on the cross-section panel for measurement.
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        var props = e.GetCurrentPoint(this).Properties;
        if (!props.IsLeftButtonPressed) return;
        if (_crossSection == null || _crossSection.Segments.Count == 0) return;
        if (!_transformValid) return;

        var pos = e.GetPosition(this);

        // Convert screen coordinates to model coordinates
        float modelX = (float)((pos.X - _currentOffsetX) / _currentScale);
        float modelY = (float)((pos.Y - _currentOffsetY) / _currentScale);
        var modelPoint = new Vector2(modelX, modelY);

        if (_measurePoint1 == null || _measurePoint2 != null)
        {
            // Start new measurement (first click or reset after completed measurement)
            _measurePoint1 = modelPoint;
            _measurePoint2 = null;
        }
        else
        {
            // Complete measurement (second click)
            _measurePoint2 = modelPoint;
        }

        InvalidateVisual();
        e.Handled = true;
    }

    private static double ComputeGridStep(float csWidth, float csHeight, double scale)
    {
        double maxDim = Math.Max(csWidth, csHeight);
        double targetPixelStep = 15; // Target grid spacing in pixels
        return targetPixelStep;
    }
}
