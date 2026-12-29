using ExtendedFormationEditor.Core.Plot;
using Noesis;

namespace ExtendedFormationEditor.UI.Plot;

/// <summary>Leader heading drawn from the plot origin to the outer ring.</summary>
internal sealed class HeadingArrow
{
    private readonly Line shaft;
    private readonly Line leftWing;
    private readonly Line rightWing;

    internal Canvas Root { get; } = new();

    internal HeadingArrow(Brush stroke)
    {
        shaft = AddLine(stroke);
        leftWing = AddLine(stroke);
        rightWing = AddLine(stroke);
    }

    internal void PointTo(float headingDegrees, float radius)
    {
        var (right, down) = PlotProjection.BearingOffset(headingDegrees, radius);
        shaft.X2 = (float)right;
        shaft.Y2 = (float)down;

        // Sweep both wings back 30 degrees from the reciprocal heading.
        PositionWing(leftWing, headingDegrees + 150);
        PositionWing(rightWing, headingDegrees + 210);
    }

    private void PositionWing(Line wing, float bearingDegrees)
    {
        const float wingLength = 10;
        var (right, down) = PlotProjection.BearingOffset(bearingDegrees, wingLength);
        wing.X1 = shaft.X2;
        wing.Y1 = shaft.Y2;
        wing.X2 = wing.X1 + (float)right;
        wing.Y2 = wing.Y1 + (float)down;
    }

    private Line AddLine(Brush stroke)
    {
        var line = new Line { Stroke = stroke, StrokeThickness = 1.5f };
        Root.Children.Add(line);

        return line;
    }
}
