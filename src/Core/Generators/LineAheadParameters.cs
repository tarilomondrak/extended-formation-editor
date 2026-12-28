namespace ExtendedFormationEditor.Core.Generators;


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
