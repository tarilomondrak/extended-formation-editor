using System;
using System.Collections.Generic;

namespace ExtendedFormationEditor.Core;

/// <summary>Range covered by a circular formation plot with equally spaced rings.</summary>
internal sealed class PlotScale
{
    internal const int RingCount = 5;
    internal static PlotScale Default { get; } = new(5);

    internal double RadiusNm { get; }
    internal double RingIntervalNm => RadiusNm / RingCount;

    private PlotScale(double radiusNm)
    {
        RadiusNm = radiusNm;
    }

    /// <summary>Fits assigned ranges inside the fourth ring, leaving room for labels.</summary>
    internal static PlotScale Fit(IEnumerable<double> rangesNm)
    {
        double farthestNm = 0;
        foreach (double rangeNm in rangesNm)
        {
            ValidateRange(rangeNm);
            farthestNm = Math.Max(farthestNm, rangeNm);
        }

        return farthestNm == 0 ? Default : FitFarthestStation(farthestNm);
    }

    /// <summary>Expand only for off-plot edits. Reloading assignments fits from scratch.</summary>
    internal PlotScale ExpandToInclude(double farthestNm)
    {
        ValidateRange(farthestNm);
        if (farthestNm <= RadiusNm * (1 + Polar.StoredRangeRelativeError))
        {
            return this;
        }

        return FitFarthestStation(farthestNm);
    }

    private static void ValidateRange(double rangeNm)
    {
        if (rangeNm < 0 || double.IsNaN(rangeNm) || double.IsInfinity(rangeNm))
        {
            throw new ArgumentOutOfRangeException(nameof(rangeNm));
        }
    }

    private static PlotScale FitFarthestStation(double farthestNm)
    {
        // A reconstructed range can land just beyond its intended ring after float storage.
        double fourthRingNm = farthestNm / (1 + Polar.StoredRangeRelativeError);
        double requiredRadiusNm = fourthRingNm * (RingCount / (RingCount - 1.0));

        // Use the sequence 0.5, 1, 2, 5, 10, 20, 50 ... even beyond the 200 NM input limit.
        double decadeNm = 1;
        while (requiredRadiusNm > 2 * decadeNm)
        {
            decadeNm *= 10;
        }

        if (requiredRadiusNm <= 0.5 * decadeNm)
        {
            return new PlotScale(0.5 * decadeNm);
        }

        return new PlotScale(requiredRadiusNm <= decadeNm ? decadeNm : 2 * decadeNm);
    }
}
