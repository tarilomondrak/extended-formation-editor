namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Angle from the front line and spacing along each wing of the Vic.</summary>
internal readonly struct VicParameters
{
    internal static VicParameters Default => new(
        LeaderPlacement.First, FormationSide.Starboard, 2, 45);

    internal LeaderPlacement LeaderPosition { get; }
    internal FormationSide FirstSide { get; }
    internal double SpacingNm { get; }
    internal double AngleDegrees { get; }

    internal VicParameters(LeaderPlacement leaderPosition, FormationSide firstSide,
        double spacingNm, double angleDegrees)
    {
        LeaderPosition = leaderPosition;
        FirstSide = firstSide;
        SpacingNm = spacingNm;
        AngleDegrees = angleDegrees;
    }
}
