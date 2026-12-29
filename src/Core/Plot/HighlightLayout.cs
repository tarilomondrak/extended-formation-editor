using System;

namespace ExtendedFormationEditor.Core.Plot;

/// <summary>Selection geometry in logical pixels relative to the centre of the plot.</summary>
internal readonly struct HighlightLayout
{
    internal const float LabelWidth = 64;
    internal const float LabelHeight = 28;
    private const float LabelGap = 7;

    internal float RingRadius { get; }
    internal float SpokeRight { get; }
    internal float SpokeDown { get; }
    internal float LabelLeft { get; }
    internal float LabelTop { get; }

    internal HighlightLayout(float right, float down, float radius,
        float halfWidth, float halfHeight)
    {
        RingRadius = (float)Math.Sqrt(right * right + down * down);
        float directionX = RingRadius > 0 ? right / RingRadius : 0;
        float directionY = RingRadius > 0 ? down / RingRadius : 0;
        SpokeRight = radius * directionX;
        SpokeDown = radius * directionY;

        // Project the upright label's half extents onto the spoke so its nearest corner
        // clears the circle. At the canvas edges prefer a readable label over clipping.
        float clearance = Math.Abs(directionX) * LabelWidth / 2
            + Math.Abs(directionY) * LabelHeight / 2;
        float distance = radius + LabelGap + clearance;
        LabelLeft = FitLabel(directionX * distance, halfWidth, LabelWidth);
        LabelTop = FitLabel(directionY * distance, halfHeight, LabelHeight);
    }

    private static float FitLabel(float centre, float availableHalfSize, float size)
    {
        return Math.Max(-availableHalfSize, Math.Min(centre - size / 2, availableHalfSize - size));
    }

    internal bool Overlaps(float left, float top, float width, float height)
    {
        return LabelLeft < left + width && LabelLeft + LabelWidth > left &&
            LabelTop < top + height && LabelTop + LabelHeight > top;
    }
}
