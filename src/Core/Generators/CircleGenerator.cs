namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Places followers evenly around the leader in station-list order.</summary>
internal static class CircleGenerator
{
    internal static GeneratedLayout Generate(int followerCount, CircleParameters parameters)
    {
        string error = RadialValidation.Validate(followerCount, parameters.Direction,
            parameters.RadiusNm, parameters.StartBearingDegrees, "start bearing");
        if (error != null)
        {
            return GeneratedLayout.Failure(error);
        }

        // Compass bearings increase clockwise. Calculate from the start, not the previous
        // follower, so a fractional interval does not accumulate error around the circle.
        double turnDegrees = parameters.Direction == RotationDirection.Clockwise ? 360 : -360;
        var positions = new FormationPosition[followerCount];
        for (int index = 0; index < followerCount; index++)
        {
            double offsetDegrees = turnDegrees * index / followerCount;
            double bearingDegrees = parameters.StartBearingDegrees + offsetDegrees;
            positions[index] = new FormationPosition(bearingDegrees, parameters.RadiusNm);
        }

        return GeneratedLayout.Create(positions);
    }
}
