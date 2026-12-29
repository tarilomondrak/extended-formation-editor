using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Plot;
using Noesis;

namespace ExtendedFormationEditor.UI.Plot;

/// <summary>Displays the last valid preview of one station on the north-up plot.</summary>
internal sealed class StationMarker
{
    private const float LabelAbovePixels = -24;
    private const float LabelBelowPixels = 6;

    private readonly StationPreview preview;
    private readonly Ellipse dot;
    private readonly TextBlock label;
    private readonly bool isLeader;

    // Neither the dot nor its grab area should obscure an editable marker underneath.
    internal Canvas Root { get; } = new() { IsHitTestVisible = false };
    internal double RangeNm => isLeader ? 0 : preview.RangeNm;
    internal BearingReference Reference => preview.Reference;
    internal (double bearingDegrees, double rangeNm) DisplayedTarget { get; private set; }

    internal StationMarker(string name, Brush highlightBrush, bool isLeader,
        StationPreview preview)
    {
        this.isLeader = isLeader;
        this.preview = preview;

        dot = AddDot(highlightBrush, isLeader ? 10 : 8);
        label = AddLabel(name);
        if (highlightBrush != null)
        {
            label.Foreground = highlightBrush;
        }
    }

    internal void StyleFollower(Brush brush, bool editable)
    {
        Root.IsHitTestVisible = editable;
        dot.Fill = brush;
        dot.Opacity = editable ? 1 : 0.7f;
    }

    internal void BindInput(EditableStation station, StationDrag drag, Action selectBearing)
    {
        // Give the small dot a forgiving grab area without enlarging its visible footprint.
        var hitArea = AddDot(new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)), 16);
        hitArea.MouseLeftButtonDown += (_, click) =>
        {
            click.Handled = true;
            if (station.IsEditable)
            {
                selectBearing();
                drag.Begin(station, this, click);
            }
        };
    }

    internal void Position(PlotProjection projection, float headingDegrees)
    {
        if (isLeader)
        {
            // The leader stays at the origin with its name opposite the heading line.
            bool arrowPointsDown = headingDegrees > 90 && headingDegrees < 270;
            Canvas.SetTop(label, arrowPointsDown ? LabelAbovePixels : LabelBelowPixels);
            return;
        }

        DisplayedTarget = preview.Coordinates;
        PositionAt(projection, headingDegrees, preview.Position.x, preview.Position.z);
    }

    internal void PreviewDrag(PlotProjection projection, float headingDegrees,
        (double bearingDegrees, double rangeNm) target)
    {
        DisplayedTarget = target;

        // The drag target is already expressed in the selected bearing frame.
        var (x, z) = Polar.Position(target.bearingDegrees, target.rangeNm, 0);
        PositionAt(projection, headingDegrees, x, z);
    }

    private void PositionAt(PlotProjection projection, float headingDegrees, float x, float z)
    {
        var (right, down) = projection.StationOffset(x, z, preview.Reference, headingDegrees);
        Canvas.SetLeft(Root, (float)right);
        Canvas.SetTop(Root, (float)down);
        Canvas.SetTop(label, LabelBelowPixels);
    }

    private Ellipse AddDot(Brush brush, float diameter)
    {
        var dot = new Ellipse { Width = diameter, Height = diameter, Fill = brush };
        Canvas.SetLeft(dot, -diameter / 2);
        Canvas.SetTop(dot, -diameter / 2);
        Root.Children.Add(dot);

        return dot;
    }

    private TextBlock AddLabel(string name)
    {
        var text = new TextBlock
        {
            Text = name,
            // A label can overlap a different ship's marker in a tight formation.
            IsHitTestVisible = false,
            Width = 120,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Canvas.SetLeft(text, -text.Width / 2);
        Root.Children.Add(text);

        return text;
    }
}
