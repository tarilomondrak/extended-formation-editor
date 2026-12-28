namespace ExtendedFormationEditor.Core.Generators;

/// <summary>The first follower's bearing uses the editor's selected reference.</summary>
internal readonly struct CircleParameters
{
    internal static CircleParameters Default => new(RotationDirection.Clockwise, 2, 0);

    internal RotationDirection Direction { get; }
    internal double RadiusNm { get; }
    internal double StartBearingDegrees { get; }

    internal CircleParameters(RotationDirection direction, double radiusNm,
        double startBearingDegrees)
    {
        Direction = direction;
        RadiusNm = radiusNm;
        StartBearingDegrees = startBearingDegrees;
    }
}
