using System;

namespace ExtendedFormationEditor.Core.Plot;

/// <summary>Projects station offsets onto a north-up plot centred on the leader.</summary>
internal sealed class PlotProjection
{
    private readonly double pixelsPerNm;
    private readonly double maximumDragRangeNm;

    internal PlotProjection(PlotScale scale, double radiusPixels)
    {
        pixelsPerNm = radiusPixels / scale.RadiusNm;
        maximumDragRangeNm = Math.Min(scale.RadiusNm, Polar.MaximumRangeNm);
    }

    /// <summary>
    /// Converts a Unity X/Z vector in the supplied reference frame to screen offsets
    /// from the centre. Off-plot stations retain their true distance without clipping.
    /// </summary>
    internal (double rightPixels, double downPixels) StationOffset(
        double x, double z, BearingReference reference, double headingDegrees)
    {
        double toNorthDegrees = Polar.FrameOffsetDegrees(
            reference, BearingReference.GridNorth, headingDegrees);
        double bearingDegrees = Polar.BearingDegrees(x, z, toNorthDegrees);
        double distancePixels = Polar.RangeNm(x, z) * pixelsPerNm;

        return BearingOffset(bearingDegrees, distancePixels);
    }

    /// <summary>
    /// Converts a pointer offset to a bearing in the editor's selected frame. Constrain the
    /// radius, not each axis, so dragging beyond the ring preserves the pointer direction.
    /// </summary>
    internal (double bearingDegrees, double rangeNm) DragTarget(
        double rightPixels, double downPixels, BearingReference reference, double headingDegrees,
        StationSnapping snapping = null)
    {
        double frameOffsetDegrees = Polar.FrameOffsetDegrees(
            BearingReference.GridNorth, reference, headingDegrees);
        double bearingDegrees = Polar.BearingDegrees(rightPixels, -downPixels, frameOffsetDegrees);
        double distancePixels = Math.Sqrt(rightPixels * rightPixels + downPixels * downPixels);
        double rangeNm = Math.Min(distancePixels / pixelsPerNm, maximumDragRangeNm);

        return snapping?.Snap(bearingDegrees, rangeNm, maximumDragRangeNm)
            ?? (bearingDegrees, rangeNm);
    }

    /// <summary>Screen offset along a grid bearing, also used to draw the heading arrow.</summary>
    internal static (double rightPixels, double downPixels) BearingOffset(
        double bearingDegrees, double distancePixels)
    {
        double radians = bearingDegrees * Math.PI / 180;

        // Compass bearings increase clockwise from north, but screen Y increases down.
        return (distancePixels * Math.Sin(radians), -distancePixels * Math.Cos(radians));
    }
}
