namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Angle is measured aft from the line abreast, spacing along the diagonal.</summary>
internal readonly struct EchelonParameters
{
    internal static EchelonParameters Default => new(FormationSide.Port, 2, 45);

    internal FormationSide Side { get; }
    internal double SpacingNm { get; }
    internal double AngleDegrees { get; }

    internal EchelonParameters(FormationSide side, double spacingNm, double angleDegrees)
    {
        Side = side;
        SpacingNm = spacingNm;
        AngleDegrees = angleDegrees;
    }
}
