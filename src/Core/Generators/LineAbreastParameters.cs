namespace ExtendedFormationEditor.Core.Generators;

/// <summary>
/// Names the leader's position, not the followers' side. A leader at the port end
/// has all followers to starboard, and vice versa.
/// </summary>
internal enum LineAbreastLeader
{
    Centre,
    PortEnd,
    StarboardEnd
}

/// <summary>Leader placement and station spacing along the line abreast.</summary>
internal readonly struct LineAbreastParameters
{
    internal static LineAbreastParameters Default => new(
        LineAbreastLeader.Centre, FormationSide.Starboard, 2);

    internal LineAbreastLeader LeaderPosition { get; }

    /// <summary>Only a centred leader alternates followers, starting on this side.</summary>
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
