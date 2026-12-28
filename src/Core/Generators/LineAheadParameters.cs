namespace ExtendedFormationEditor.Core.Generators;

/// <summary>
/// Followers extend aft when the leader is first and forward when the leader is last.
/// Spacing is the distance between successive stations in nautical miles.
/// </summary>
internal readonly struct LineAheadParameters
{
    internal static LineAheadParameters Default => new(LeaderPlacement.First, 2);

    internal LeaderPlacement LeaderPosition { get; }
    internal double SpacingNm { get; }

    internal LineAheadParameters(LeaderPlacement leaderPosition, double spacingNm)
    {
        LeaderPosition = leaderPosition;
        SpacingNm = spacingNm;
    }
}
