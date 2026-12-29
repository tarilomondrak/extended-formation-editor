using System;
using System.Collections.Generic;
using System.Linq;

namespace ExtendedFormationEditor.Core.Plot;

/// <summary>Geographical extent of the circular formation plot.</summary>
internal sealed class PlotScale
{
    // Reserve the outer fifth for labels regardless of how many rings the grid shows.
    private const double StationFitFraction = 0.8;
    internal static PlotScale Default { get; } = new(5);

    internal double RadiusNm { get; }
    internal bool CanZoomOut => RadiusNm < Polar.MaximumRangeNm;

    private PlotScale(double radiusNm)
    {
        RadiusNm = radiusNm;
    }

    /// <summary>Leave the outer fifth of the plot free when fitting assignments.</summary>
    internal static PlotScale Fit(IEnumerable<double> rangesNm)
    {
        double farthestNm = 0;
        foreach (double rangeNm in rangesNm)
        {
            ValidateRange(rangeNm);
            farthestNm = Math.Max(farthestNm, rangeNm);
        }

        return farthestNm == 0 ? Default : AtLeast(farthestNm / StationFitFraction);
    }

    internal PlotScale ExpandToInclude(double farthestNm)
    {
        ValidateRange(farthestNm);

        return Fits(farthestNm, RadiusNm) ? this : AtLeast(farthestNm / StationFitFraction);
    }

    /// <summary>Snap targets can use the full radius, including the boundary.</summary>
    internal PlotScale WithMinimumRadius(double minimumRadiusNm)
    {
        return RadiusNm >= minimumRadiusNm ? this : AtLeast(minimumRadiusNm);
    }

    internal PlotScale ZoomIn(double farthestNm)
    {
        ValidateRange(farthestNm);
        double previousNm = RadiiNm().TakeWhile(radius => radius < RadiusNm).LastOrDefault();

        if (previousNm == 0 || !Fits(farthestNm, previousNm))
        {
            return this;
        }

        return new PlotScale(previousNm);
    }

    internal PlotScale ZoomOut()
    {
        if (!CanZoomOut)
        {
            return this;
        }

        return new PlotScale(RadiiNm().First(radius => radius > RadiusNm));
    }

    private static void ValidateRange(double rangeNm)
    {
        if (rangeNm < 0 || double.IsNaN(rangeNm) || double.IsInfinity(rangeNm))
        {
            throw new ArgumentOutOfRangeException(nameof(rangeNm));
        }
    }

    private static bool Fits(double rangeNm, double radiusNm)
    {
        // A reconstructed range can land just beyond its intended ring after float storage.
        return rangeNm <= radiusNm * (1 + Polar.StoredRangeRelativeError);
    }

    /// <summary>Round up to a supported radius without adding station clearance.</summary>
    internal static PlotScale AtLeast(double minimumRadiusNm)
    {
        ValidateRange(minimumRadiusNm);

        return new PlotScale(RadiiNm().First(radius => Fits(minimumRadiusNm, radius)));
    }

    /// <summary>Unbounded 0.5, 1, 2, 5… NM sequence shared by zoom levels and grid spacing.</summary>
    // Existing game assignments may extend beyond the editor's 200 NM input limit.
    internal static IEnumerable<double> RadiiNm()
    {
        yield return 0.5;
        for (double decadeNm = 1; ; decadeNm *= 10)
        {
            yield return decadeNm;
            yield return 2 * decadeNm;
            yield return 5 * decadeNm;
        }
    }
}
