namespace ExtendedFormationEditor.Core.Generators;

internal enum LineAbreastLeader
{
    Centre,
    PortEnd,
    StarboardEnd
}

internal readonly struct LineAbreastParameters
{
    internal static LineAbreastParameters Default => new(
        LineAbreastLeader.Centre, FormationSide.Starboard, 2);

    internal LineAbreastLeader LeaderPosition { get; }
    internal FormationSide FirstSide { get; }
    internal double SpacingNm { get; }

    internal LineAbreastParameters(LineAbreastLeader leaderPosition, FormationSide firstSide,
        double spacingNm)
    {
        LeaderPosition = leaderPosition;
        FirstSide = firstSide;
        SpacingNm = spacingNm;
    }
}
