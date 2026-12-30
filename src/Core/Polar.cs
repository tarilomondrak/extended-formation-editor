using System;
using System.Globalization;

namespace ExtendedFormationEditor.Core;

/// <summary>
/// Converts between Sea Power's horizontal station offsets and compass bearings.
/// X points east and Z north in a fixed formation, or starboard and ahead in a
/// rotating formation. All bearings are clockwise in degrees, all ranges in NM.
/// </summary>
internal static class Polar
{
    internal const double MaximumRangeNm = 200;
    internal const double MaximumBearingDegrees = 360;

    // Rounding each Unity component to a float introduces at most 2^-24 relative
    // error for normal values. The same bound applies to the vector length.
    internal const double StoredRangeRelativeError = 1.0 / (1 << 24);

    // Sea Power's StationViewModel.UpdateStation scales the plot using this factor.
    private const double UnityUnitsPerNauticalMile = 27.559496;
    private const double RadiansPerDegree = Math.PI / 180;

    /// <summary>Normalizes an angle into the interval [0, 360).</summary>
    public static double Wrap(double degrees)
    {
        // C# preserves the sign of a negative dividend in a remainder.
        return (degrees % 360 + 360) % 360;
    }

    /// <summary>Scale nautical mile offsets to stored units without changing their frame.</summary>
    internal static (float x, float z) FromNauticalMiles(double xNm, double zNm)
    {
        return ((float)(xNm * UnityUnitsPerNauticalMile), (float)(zNm * UnityUnitsPerNauticalMile));
    }

    /// <summary>Project an unrounded bow target directly into Sea Power's NM offsets.</summary>
    internal static (float starboardNm, float aheadNm) BowOffsetNm(
        double bearingDegrees, double rangeNm)
    {
        // Avoid a second float rounding through world units, especially at the 200 NM limit.
        double radians = Wrap(bearingDegrees) * RadiansPerDegree;

        return ((float)(rangeNm * Math.Sin(radians)), (float)(rangeNm * Math.Cos(radians)));
    }

    /// <summary>Returns the horizontal distance from the leader in nautical miles.</summary>
    public static double RangeNm(double x, double z)
    {
        double distanceInUnityUnits = Math.Sqrt(x * x + z * z);

        return distanceInUnityUnits / UnityUnitsPerNauticalMile;
    }

    /// <summary>Converts a stored direction to a bearing in the displayed frame.</summary>
    public static double BearingDegrees(double x, double z, double frameOffsetDegrees)
    {
        // Compass zero is +Z. Measuring towards +X puts east at 90 degrees.
        double storedDegrees = Math.Atan2(x, z) / RadiansPerDegree;

        return Wrap(storedDegrees + frameOffsetDegrees);
    }

    /// <summary>Angle to add when moving from stored to displayed bearings.</summary>
    public static double FrameOffsetDegrees(
        BearingReference stored, BearingReference selected, double headingDegrees)
    {
        // Both frames use north or the bow as zero. Matching frames cancel out.
        double storageZeroDegrees = stored == BearingReference.RelativeToBow ? headingDegrees : 0;
        double displayZeroDegrees = selected == BearingReference.RelativeToBow ? headingDegrees : 0;

        return storageZeroDegrees - displayZeroDegrees;
    }

    /// <summary>Projects a displayed bearing and range into the stored X/Z frame.</summary>
    public static (float x, float z) Position(
        double bearingDegrees, double rangeNm, double frameOffsetDegrees)
    {
        double storedRadians = (bearingDegrees - frameOffsetDegrees) * RadiansPerDegree;
        double distanceInUnityUnits = rangeNm * UnityUnitsPerNauticalMile;

        // At zero bearing the whole offset is forward, hence cosine on Z.
        float x = (float)(distanceInUnityUnits * Math.Sin(storedRadians));
        float z = (float)(distanceInUnityUnits * Math.Cos(storedRadians));

        return (x, z);
    }

    /// <summary>
    /// Returns coordinates in the selected station-keeping frame. Untouched bearings
    /// keep their grid direction at Apply; typed bearings already use the new frame.
    /// Also supplies the resolved bearing and range before float conversion for display.
    /// </summary>
    public static (float x, float z) CalculateEditedPosition(
        float x, float z, double frameOffsetDegrees, double? bearingDegrees, double? rangeNm,
        out (double bearingDegrees, double rangeNm) coordinates)
    {
        coordinates = (bearingDegrees ?? BearingDegrees(x, z, frameOffsetDegrees),
            rangeNm ?? RangeNm(x, z));

        if (frameOffsetDegrees == 0 && !bearingDegrees.HasValue && !rangeNm.HasValue)
        {
            return (x, z);
        }

        // The selected frame becomes the storage frame, so do not undo the rotation.
        return Position(coordinates.bearingDegrees, coordinates.rangeNm, 0);
    }

    /// <summary>Round before assigning the port sign so north and astern stay unambiguous.</summary>
    public static string FormatBearing(double degrees,
        BearingReference reference = BearingReference.GridNorth)
    {
        double rounded = Wrap(Math.Round(degrees, MidpointRounding.AwayFromZero));
        if (reference == BearingReference.RelativeToBow && rounded > 180)
        {
            rounded -= MaximumBearingDegrees;
        }

        return rounded.ToString("000", CultureInfo.InvariantCulture);
    }

    /// <summary>Convert a typed full-circle bearing without rounding away decimal places.</summary>
    internal static string FormatBowInput(string text)
    {
        // Decimal subtraction avoids displaying binary artifacts such as 330.1 - 360.
        const NumberStyles styles = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
        if (!decimal.TryParse(text.Trim().Replace(',', '.'), styles, CultureInfo.InvariantCulture,
            out decimal degrees) || Math.Abs(degrees) > 360)
        {
            return text;
        }

        if (degrees > -180 && degrees <= 180)
        {
            return text;
        }

        decimal signedDegrees = degrees > 180 ? degrees - 360 : degrees + 360;

        return signedDegrees.ToString("000.############################", CultureInfo.InvariantCulture);
    }

    /// <summary>Show hundredths below 1 NM and tenths from 1 NM onward.</summary>
    public static string FormatRange(double rangeNm)
    {
        int decimals = rangeNm < 1 ? 2 : 1;
        double rounded = Math.Round(rangeNm, decimals, MidpointRounding.AwayFromZero);

        return rounded.ToString(rounded < 1 ? "0.00" : "0.0", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Accepts one turn in either direction. Negative bearings are counterclockwise
    /// from the selected reference, so -90° is 270° (port in the bow-relative frame).
    /// </summary>
    public static bool TryParseBearing(string text, out double degrees)
    {
        if (!TryParseDecimal(text, out degrees, NumberStyles.AllowLeadingSign) ||
            double.IsNaN(degrees) || Math.Abs(degrees) > MaximumBearingDegrees)
        {
            return false;
        }

        if (degrees < 0)
        {
            degrees += MaximumBearingDegrees;
        }

        if (degrees == MaximumBearingDegrees)
        {
            degrees = 0;
        }

        return true;
    }

    /// <summary>Accepts positive station ranges in nautical miles up to the editor limit.</summary>
    public static bool TryParseRange(string text, out double rangeNm)
    {
        return TryParseDecimal(text, out rangeNm) && rangeNm > 0 && rangeNm <= MaximumRangeNm;
    }

    internal static bool TryParseDecimal(
        string text, out double value, NumberStyles extraStyles = NumberStyles.None)
    {
        string normalized = text.Trim().Replace(',', '.');

        return double.TryParse(normalized, NumberStyles.AllowDecimalPoint | extraStyles,
            CultureInfo.InvariantCulture, out value);
    }
}
