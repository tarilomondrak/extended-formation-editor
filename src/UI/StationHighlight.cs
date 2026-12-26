using ExtendedFormationEditor.Core;
using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>Shared focus colour and plot visuals for the station being edited.</summary>
internal sealed class StationHighlight
{
    // The native selected-item red already means an editable follower on the plot.
    private static Color Cyan(byte alpha) => Color.FromArgb(alpha, 0, 220, 245);

    internal static Brush CreateRowBrush() => new SolidColorBrush(Cyan(40));

    internal Line BearingLine { get; } = new()
    {
        IsHitTestVisible = false,
        Stroke = new SolidColorBrush(Cyan(255)),
        StrokeThickness = 1.5f
    };

    internal Canvas Marker { get; } = new() { IsHitTestVisible = false };

    internal StationHighlight()
    {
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
        BearingLine.Visibility = Visibility.Collapsed;
        Marker.Visibility = Visibility.Collapsed;
    }

    internal void ShowAt(StationMarker station)
    {
        // Both layers use the leader as origin. Reuse the projected marker position exactly.
        float right = Canvas.GetLeft(station.Root);
        float down = Canvas.GetTop(station.Root);
        BearingLine.X2 = right;
        BearingLine.Y2 = down;
        Canvas.SetLeft(Marker, right);
        Canvas.SetTop(Marker, down);
        BearingLine.Visibility = Visibility.Visible;
        Marker.Visibility = Visibility.Visible;
    }
}
