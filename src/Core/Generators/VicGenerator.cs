namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Alternates followers between two wings meeting at the leader.</summary>
internal static class VicGenerator
{
    internal static GeneratedLayout Generate(int followerCount, VicParameters parameters)
    {
        if (parameters.LeaderPosition is not (LeaderPlacement.First or LeaderPlacement.Last))
        {
            return GeneratedLayout.Failure("Select a leader position.");
        }

        // At 90° the wings coincide and each pair would share a station.
        double angleDegrees = parameters.AngleDegrees;
        if (double.IsNaN(angleDegrees) || angleDegrees < 0 || angleDegrees >= 90)
        {
            return GeneratedLayout.Failure("Enter an angle from 0 to less than 90 degrees.");
        }

        // Reflect both wings across the front line without swapping port and starboard.
        double aftDegrees = parameters.LeaderPosition == LeaderPlacement.First
            ? angleDegrees
            : -angleDegrees;

        return LinearLayout.AlternatingWings(followerCount, parameters.SpacingNm,
            parameters.FirstSide, portDegrees: 270 - aftDegrees, starboardDegrees: 90 + aftDegrees);
    }
}
