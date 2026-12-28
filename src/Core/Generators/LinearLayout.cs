namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Positions measured along a straight wing from the leader outwards.</summary>
internal static class LinearLayout
{
    internal static GeneratedLayout SingleWing(int followerCount, double spacingNm,
        double bearingDegrees)
    {
        string error = ValidateSpacing(followerCount, spacingNm);
        if (error != null)
        {
            return GeneratedLayout.Failure(error);
        }

        var positions = new FormationPosition[followerCount];
        for (int index = 0; index < followerCount; index++)
        {
            positions[index] = new FormationPosition(bearingDegrees, (index + 1) * spacingNm);
        }

        return GeneratedLayout.Create(positions);
    }

    internal static GeneratedLayout AlternatingWings(int followerCount, double spacingNm,
        FormationSide firstSide, double portDegrees, double starboardDegrees)
    {
        if (firstSide is not (FormationSide.Port or FormationSide.Starboard))
        {
            return GeneratedLayout.Failure("Select the first side.");
        }

        // Each pair shares a range. An unpaired follower goes on the first side.
        int longestWingCount = followerCount / 2 + followerCount % 2;
        string error = ValidateSpacing(longestWingCount, spacingNm);
        if (error != null)
        {
            return GeneratedLayout.Failure(error);
        }

        var positions = new FormationPosition[followerCount];
        bool placeToPort = firstSide == FormationSide.Port;
        for (int index = 0; index < followerCount; index++)
        {
            double rangeNm = (index / 2 + 1) * spacingNm;
            double bearingDegrees = placeToPort ? portDegrees : starboardDegrees;
            positions[index] = new FormationPosition(bearingDegrees, rangeNm);
            placeToPort = !placeToPort;
        }

        return GeneratedLayout.Create(positions);
    }

    private static string ValidateSpacing(int longestWingCount, double spacingNm)
    {
        if (longestWingCount <= 0)
        {
            return "No editable followers.";
        }

        if (double.IsNaN(spacingNm) || spacingNm <= 0 || spacingNm > Polar.MaximumRangeNm)
        {
            return $"Enter spacing above 0 and up to {Polar.MaximumRangeNm} NM.";
        }

        double farthestRangeNm = longestWingCount * spacingNm;
        if (farthestRangeNm > Polar.MaximumRangeNm)
        {
            return $"Reduce spacing. The farthest station would exceed {Polar.MaximumRangeNm} NM.";
        }

        return null;
    }
}
