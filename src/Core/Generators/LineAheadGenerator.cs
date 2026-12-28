namespace ExtendedFormationEditor.Core.Generators;

/// <summary>The first eligible follower stays nearest the leader at either end.</summary>
internal static class LineAheadGenerator
{
    internal static GeneratedLayout Generate(int followerCount, LineAheadParameters parameters)
    {
        double spacingNm = parameters.SpacingNm;

        return parameters.LeaderPosition switch
        {
            LeaderPlacement.First => LinearLayout.SingleWing(followerCount, spacingNm, 180),
            LeaderPlacement.Last => LinearLayout.SingleWing(followerCount, spacingNm, 0),
            _ => GeneratedLayout.Failure("Select a leader position.")
        };
    }
}
