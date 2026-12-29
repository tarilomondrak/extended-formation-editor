using System;

namespace ExtendedFormationEditor.Core.Plot;

/// <summary>Visible guides on a north-up plot, independent of the actual drag resolution.</summary>
internal sealed class PlotGridLayout
{
    internal const int MaximumRings = 10;
    internal const int MaximumDiameters = 12;
    private const int DefaultRings = 5;
    private const int DefaultSpokeDegrees = 30;
    private readonly double radiusNm;

    internal BearingReference Reference { get; }
    internal double RingIntervalNm { get; }
    internal int RingCount { get; }
    internal int SpokeIntervalDegrees { get; }
    internal int DiameterCount => 180 / SpokeIntervalDegrees;

    internal PlotGridLayout(PlotScale scale, StationSnapping snapping, BearingReference reference)
    {
        radiusNm = scale.RadiusNm;
        Reference = reference;
        RingIntervalNm = ChooseRingInterval(snapping);

        // A partial final interval ends at the plot boundary, not another snap target.
        RingCount = (int)Math.Ceiling(radiusNm / RingIntervalNm);
        SpokeIntervalDegrees = snapping.Enabled
            ? ChooseSpokeInterval(snapping.BearingStepDegrees)
            : DefaultSpokeDegrees;
    }

    internal double RingRadiusFraction(int index)
    {
        return Math.Min((index + 1) * RingIntervalNm / radiusNm, 1);
    }

    internal bool IsRingDashed(int index)
    {
        // A partial interval marks the plot limit rather than a reachable snap range.
        if (index == RingCount - 1)
        {
            return RingCount * RingIntervalNm > radiusNm;
        }

        // Ring indices start at zero. Keep the second, fourth, ... tenth rings solid.
        return RingCount == MaximumRings && index % 2 == 0;
    }

    internal bool IsSpokeDashed(int index) => SpokeIntervalDegrees == 15 && index % 2 != 0;

    // Test the bearing before rotation so the four axes follow the selected reference.
    internal bool IsPrincipalSpoke(int index) => index * SpokeIntervalDegrees % 90 == 0;

    internal double SpokeBearingDegrees(int index, double headingDegrees)
    {
        double zeroDegrees = Polar.FrameOffsetDegrees(
            Reference, BearingReference.GridNorth, headingDegrees);

        return Polar.Wrap(zeroDegrees + index * SpokeIntervalDegrees);
    }

    private double ChooseRingInterval(StationSnapping snapping)
    {
        if (!snapping.Enabled || snapping.RangeStepNm > radiusNm)
        {
            return radiusNm / DefaultRings;
        }

        // The supported steps are exact multiples of half a mile. Skip scales such as
        // 5 NM for a 2 NM step, where alternate rings would miss valid snap positions.
        foreach (double intervalNm in PlotScale.RadiiNm())
        {
            if (intervalNm > radiusNm)
            {
                break;
            }

            if (intervalNm * MaximumRings >= radiusNm && intervalNm % snapping.RangeStepNm == 0)
            {
                return intervalNm;
            }
        }

        throw new InvalidOperationException("No compatible ring interval.");
    }

    private static int ChooseSpokeInterval(int stepDegrees)
    {
        if (stepDegrees <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stepDegrees));
        }

        // Each diameter supplies two spokes. Preserve all four axes of the selected frame.
        for (int degrees = stepDegrees; degrees <= 90; degrees += stepDegrees)
        {
            if (degrees >= 180 / MaximumDiameters && 90 % degrees == 0)
            {
                return degrees;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(stepDegrees));
    }
}
