namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Places followers across the selected forward axis, nearest stations first.</summary>
internal static class LineAbreastGenerator
{
    private const double PortDegrees = 270;
    private const double StarboardDegrees = 90;

    internal static GeneratedLayout Generate(int followerCount, LineAbreastParameters parameters)
    {
        double spacingNm = parameters.SpacingNm;

        return parameters.LeaderPosition switch
        {
            LineAbreastLeader.Centre => LinearLayout.AlternatingWings(
                followerCount, spacingNm, parameters.FirstSide, PortDegrees, StarboardDegrees),
            LineAbreastLeader.PortEnd =>
                LinearLayout.SingleWing(followerCount, spacingNm, StarboardDegrees),
            LineAbreastLeader.StarboardEnd =>
                LinearLayout.SingleWing(followerCount, spacingNm, PortDegrees),
            _ => GeneratedLayout.Failure("Select a leader position.")
        };
    }
}
