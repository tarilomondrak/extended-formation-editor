using System;

namespace ExtendedFormationEditor.Core;

/// <summary>Session preferences for snapping drag targets in the selected bearing frame.</summary>
internal sealed class StationSnapping
{
    internal bool Enabled { get; set; }
    internal int BearingStepDegrees { get; set; } = 30;
    internal double RangeStepNm { get; set; } = 1;

    internal (double bearingDegrees, double rangeNm) Snap(
        double bearingDegrees, double rangeNm, double maximumRangeNm)
    {
        // Leave the exact centre invalid so a drop there still cancels the edit.
        if (!Enabled || rangeNm == 0)
        {
            return (bearingDegrees, rangeNm);
        }

        double snappedBearingDegrees = RoundToStep(Polar.Wrap(bearingDegrees), BearingStepDegrees);
        double snappedRangeNm = SnapRange(rangeNm, maximumRangeNm);

        return (Polar.Wrap(snappedBearingDegrees), snappedRangeNm);
    }

    private double SnapRange(double rangeNm, double maximumRangeNm)
    {
        // The plot may be smaller than one increment. Keep free range movement in that case.
        if (RangeStepNm > maximumRangeNm)
        {
            return rangeNm;
        }

        double lastStepNm = Math.Floor(maximumRangeNm / RangeStepNm) * RangeStepNm;
        double snappedNm = RoundToStep(rangeNm, RangeStepNm);

        return Math.Max(RangeStepNm, Math.Min(snappedNm, lastStepNm));
    }

    private static double RoundToStep(double value, double step)
    {
        // Both inputs are nonnegative, so ties go clockwise or outward.
        return Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
    }
}
