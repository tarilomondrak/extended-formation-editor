using System;
using System.Collections.ObjectModel;

namespace ExtendedFormationEditor.Core.Plot;

/// <summary>Session preferences for snapping drag targets in the selected bearing frame.</summary>
internal sealed class StationSnapping
{
    private const int MinimumRangeSteps = 2;

    internal static readonly ReadOnlyCollection<int> BearingStepsDegrees =
        Array.AsReadOnly(new[] { 5, 10, 15, 30, 45, 90 });

    // Zoom searches from the largest step down, so keep these in ascending order.
    internal static readonly ReadOnlyCollection<double> RangeStepsNm =
        Array.AsReadOnly(new[] { 0.5, 1, 2, 5, 10 });
    internal bool Enabled { get; set; }
    internal int BearingStepDegrees { get; set; } = 30;
    internal double RangeStepNm { get; set; } = 1;

    /// <summary>Start another plot with the same settings but independent zoom adjustments.</summary>
    internal StationSnapping Copy() => new()
    {
        Enabled = Enabled,
        BearingStepDegrees = BearingStepDegrees,
        RangeStepNm = RangeStepNm
    };

    /// <summary>Keep two distinct non-zero drag targets available while snapping.</summary>
    internal double MinimumPlotRadiusNm => Enabled ? MinimumRangeSteps * RangeStepNm : 0;

    /// <summary>Preview a manual zoom without changing the selected snap step.</summary>
    internal (PlotScale scale, double rangeStepNm) PlanZoomIn(PlotScale current, double farthestNm)
    {
        PlotScale closer = current.ZoomIn(farthestNm);
        if (closer == current || closer.RadiusNm >= MinimumPlotRadiusNm)
        {
            return (closer, RangeStepNm);
        }

        // Keep the coarsest supported step that leaves two non-zero snap targets.
        for (int index = RangeStepsNm.Count - 1; index >= 0; index--)
        {
            double stepNm = RangeStepsNm[index];
            if (MinimumRangeSteps * stepNm <= closer.RadiusNm)
            {
                return (closer, stepNm);
            }
        }

        return (current, RangeStepNm);
    }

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
        // Guard callers supplying a tighter drag limit than the editor's minimum zoom.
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
