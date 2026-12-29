using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Plot;
using Noesis;

namespace ExtendedFormationEditor.UI.Plot;

/// <summary>Shared focus colour and plot visuals for the station being edited.</summary>
internal sealed class StationHighlight
{
    private const float StrokeWidth = 1.25f;
    private const byte GuideAlpha = 204; // 80% opacity, independent of the marker and readout.
    private const float EdgeTolerancePixels = 0.01f;
    // Noesis measures dashes in stroke widths. Keep the original six-pixel dash and gap.
    private const string DashPattern = "4.8 4.8";
    private readonly PlotGrid grid;

    // The native selected-item red already means an editable follower on the plot.
    private static Color Cyan(byte alpha) => Color.FromArgb(alpha, 0, 220, 245);

    internal static Brush CreateRowBrush() => new SolidColorBrush(Cyan(40));

    internal Line BearingLine { get; } = new()
    {
        IsHitTestVisible = false,
        Stroke = new SolidColorBrush(Cyan(GuideAlpha)),
        StrokeThickness = StrokeWidth,
        StrokeDashArray = DashPattern
    };

    internal Ellipse RangeRing { get; } = new()
    {
        IsHitTestVisible = false,
        Stroke = new SolidColorBrush(Cyan(GuideAlpha)),
        StrokeThickness = StrokeWidth,
        StrokeDashArray = DashPattern
    };

    internal TextBlock Readout { get; } = new()
    {
        IsHitTestVisible = false,
        Foreground = new SolidColorBrush(Cyan(255)),
        TextAlignment = TextAlignment.Center,
        FontSize = 12,
        LineHeight = HighlightLayout.LabelHeight / 2,
        Width = HighlightLayout.LabelWidth,
        Height = HighlightLayout.LabelHeight
    };

    internal Canvas Marker { get; } = new() { IsHitTestVisible = false };

    internal StationHighlight(PlotGrid grid)
    {
        this.grid = grid;
        AddCircle(20, Cyan(55));
        AddCircle(10, Cyan(255));
        Hide();
    }

    private void AddCircle(float diameter, Color colour)
    {
        var circle = new Ellipse
        {
            Width = diameter,
            Height = diameter,
            Fill = new SolidColorBrush(colour)
        };
        Canvas.SetLeft(circle, -diameter / 2);
        Canvas.SetTop(circle, -diameter / 2);
        Marker.Children.Add(circle);
    }

    internal void Hide()
    {
        Marker.Visibility = Visibility.Collapsed;
        HideGuides();
    }

    private void HideGuides()
    {
        BearingLine.Visibility = Visibility.Collapsed;
        RangeRing.Visibility = Visibility.Collapsed;
        Readout.Visibility = Visibility.Collapsed;
        grid.UpdateLabelVisibility(null);
    }

    internal void ShowAt(StationMarker station, float radiusPixels, Canvas canvas)
    {
        // Both layers use the leader as origin. Use the actual marker even during a drag.
        float right = Canvas.GetLeft(station.Root);
        float down = Canvas.GetTop(station.Root);
        Canvas.SetLeft(Marker, right);
        Canvas.SetTop(Marker, down);
        Marker.Visibility = Visibility.Visible;

        var layout = new HighlightLayout(right, down, radiusPixels,
            canvas.ActualWidth / 2, canvas.ActualHeight / 2);
        if (layout.RingRadius == 0)
        {
            // A drop on the leader cancels the edit and has no meaningful bearing.
            HideGuides();
            return;
        }

        PositionGuides(layout, radiusPixels);
        ShowReadout(layout, station);
    }

    private void PositionGuides(HighlightLayout layout, float radiusPixels)
    {
        BearingLine.X2 = layout.SpokeRight;
        BearingLine.Y2 = layout.SpokeDown;
        BearingLine.Visibility = Visibility.Visible;

        // A numeric edit can temporarily exceed the plot until the field loses focus.
        if (layout.RingRadius > radiusPixels + EdgeTolerancePixels)
        {
            RangeRing.Visibility = Visibility.Collapsed;
            return;
        }

        RangeRing.Width = 2 * layout.RingRadius;
        RangeRing.Height = 2 * layout.RingRadius;
        Canvas.SetLeft(RangeRing, -layout.RingRadius);
        Canvas.SetTop(RangeRing, -layout.RingRadius);
        RangeRing.Visibility = Visibility.Visible;
    }

    private void ShowReadout(HighlightLayout layout, StationMarker station)
    {
        var (bearingDegrees, rangeNm) = station.DisplayedTarget;
        string bearing = Polar.FormatBearing(bearingDegrees, station.Reference);
        string range = Polar.FormatRange(rangeNm);
        Readout.Text = $"{bearing}°\n{range} NM";
        Canvas.SetLeft(Readout, layout.LabelLeft);
        Canvas.SetTop(Readout, layout.LabelTop);
        Readout.Visibility = Visibility.Visible;
        grid.UpdateLabelVisibility(layout);
    }
}
