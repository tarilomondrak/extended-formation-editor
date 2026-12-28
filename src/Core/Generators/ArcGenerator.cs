namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Places followers at a fixed radius, including both endpoints of an open arc.</summary>
internal static class ArcGenerator
{
    internal static GeneratedLayout Generate(int followerCount, ArcParameters parameters)
    {
        string error = RadialValidation.Validate(followerCount, parameters.Direction,
            parameters.RadiusNm, parameters.CentreBearingDegrees, "centre bearing");
        if (error != null)
        {
            return GeneratedLayout.Failure(error);
        }

        double widthDegrees = parameters.WidthDegrees;
        if (double.IsNaN(widthDegrees) || widthDegrees <= 0 || widthDegrees >= 360)
        {
            return GeneratedLayout.Failure("Enter an arc width greater than 0 and less than 360 degrees.");
        }

        return PlaceFollowers(followerCount, parameters);
    }

    private static GeneratedLayout PlaceFollowers(int followerCount, ArcParameters parameters)
    {
        var positions = new FormationPosition[followerCount];
        int lastIndex = followerCount - 1;
        for (int index = 0; index < followerCount; index++)
        {
            // Span -½ to +½ of the width. A lone follower sits on the centre bearing.
            double fraction = lastIndex == 0 ? 0 : (double)index / lastIndex - 0.5;
            double offsetDegrees = fraction * parameters.WidthDegrees;
            double bearingDegrees = parameters.CentreBearingDegrees + offsetDegrees;

            // Reverse assignment, not the calculation, so both directions use identical bearings.
            int stationIndex = parameters.Direction == RotationDirection.Clockwise
                ? index
                : lastIndex - index;
            positions[stationIndex] = new FormationPosition(bearingDegrees, parameters.RadiusNm);
        }

        return GeneratedLayout.Create(positions);
    }
}
