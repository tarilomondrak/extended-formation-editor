using System;

namespace ExtendedFormationEditor.Core.Generators;

/// <summary>Shared input limits for Circle and Arc before calculating angular offsets.</summary>
internal static class RadialValidation
{
    internal static string Validate(int followerCount, RotationDirection direction,
        double radiusNm, double bearingDegrees, string bearingLabel)
    {
        if (followerCount <= 0)
        {
            return "No editable followers.";
        }

        if (direction is not (RotationDirection.Clockwise or RotationDirection.Counterclockwise))
        {
            return "Select a direction.";
        }

        if (double.IsNaN(radiusNm) || radiusNm <= 0 || radiusNm > Polar.MaximumRangeNm)
        {
            return $"Enter a radius above 0 and up to {Polar.MaximumRangeNm} NM.";
        }

        if (double.IsNaN(bearingDegrees) || Math.Abs(bearingDegrees) > Polar.MaximumBearingDegrees)
        {
            return $"Enter a {bearingLabel} within ±{Polar.MaximumBearingDegrees} degrees.";
        }

        return null;
    }
}
