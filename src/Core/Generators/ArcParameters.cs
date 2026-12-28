namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Total angular width about the centre in the selected bearing reference.</summary>
internal readonly struct ArcParameters
{
    internal static ArcParameters Default => new(RotationDirection.Clockwise, 2, 0, 120);

    internal RotationDirection Direction { get; }
    internal double RadiusNm { get; }
    internal double CentreBearingDegrees { get; }
    internal double WidthDegrees { get; }

    internal ArcParameters(RotationDirection direction, double radiusNm,
        double centreBearingDegrees, double widthDegrees)
    {
        Direction = direction;
        RadiusNm = radiusNm;
        CentreBearingDegrees = centreBearingDegrees;
        WidthDegrees = widthDegrees;
    }
}
