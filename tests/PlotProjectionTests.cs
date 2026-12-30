using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Plot;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class PlotProjectionTests
{
    // A 5 NM radius at 200 pixels gives 40 pixels per NM.
    private readonly PlotProjection plot = new(PlotScale.Fit(new[] { 4.0 }), 200);
    private const double TolerancePixels = 0.00001;

    [TestCase(0, 0, -200)]
    [TestCase(90, 200, 0)]
    [TestCase(225, -141.421356, 141.421356)]
    public void HeadingArrowPointsAlongGridBearing(
        double headingDegrees, double expectedRight, double expectedDown)
    {
        var offset = PlotProjection.BearingOffset(headingDegrees, 200);

        Assert.That(offset.rightPixels, Is.EqualTo(expectedRight).Within(TolerancePixels));
        Assert.That(offset.downPixels, Is.EqualTo(expectedDown).Within(TolerancePixels));
    }

    [Test]
    public void FrigateDuoFitsAsternStationOppositeHeadingArrow()
    {
        var (x, z) = Polar.Position(180, 1.5, 0);
        var scale = PlotScale.Fit(new[] { Polar.RangeNm(x, z) });
        var projection = new PlotProjection(scale, 200);
        var arrow = PlotProjection.BearingOffset(343, 200);
        var follower = projection.StationOffset(x, z, BearingReference.RelativeToBow, 343);

        Assert.That(scale.RadiusNm, Is.EqualTo(2));
        Assert.That(follower.rightPixels,
            Is.EqualTo(-0.75 * arrow.rightPixels).Within(TolerancePixels));
        Assert.That(follower.downPixels,
            Is.EqualTo(-0.75 * arrow.downPixels).Within(TolerancePixels));
    }

    [TestCase(0, 0, -80)]
    [TestCase(90, 80, 0)]
    [TestCase(180, 0, 80)]
    [TestCase(270, -80, 0)]
    [TestCase(45, 56.5685425, -56.5685425)]
    public void GridStationsStayNorthUpRegardlessOfHeading(
        double bearingDegrees, double expectedRight, double expectedDown)
    {
        var (x, z) = Polar.Position(bearingDegrees, 2, 0);
        var offset = plot.StationOffset(x, z, BearingReference.GridNorth, headingDegrees: 123);

        Assert.That(offset.rightPixels, Is.EqualTo(expectedRight).Within(TolerancePixels));
        Assert.That(offset.downPixels, Is.EqualTo(expectedDown).Within(TolerancePixels));
    }

    [TestCase(90, 0, 80, 0)]
    [TestCase(90, -90, 0, -80)]
    [TestCase(90, 90, 0, 80)]
    [TestCase(359, 1, 0, -80)]
    [TestCase(1, -1, 0, -80)]
    public void RelativeStationsRotateClockwiseWithTheBow(
        double headingDegrees, double bearingDegrees, double expectedRight, double expectedDown)
    {
        var (x, z) = Polar.Position(bearingDegrees, 2, 0);
        var offset = plot.StationOffset(x, z, BearingReference.RelativeToBow, headingDegrees);

        Assert.That(offset.rightPixels, Is.EqualTo(expectedRight).Within(TolerancePixels));
        Assert.That(offset.downPixels, Is.EqualTo(expectedDown).Within(TolerancePixels));
    }

    [Test]
    public void LeaderRemainsAtTheCentre()
    {
        var offset = plot.StationOffset(0, 0, BearingReference.RelativeToBow, 235);

        Assert.That(offset, Is.EqualTo((0.0, 0.0)));
    }

    [Test]
    public void SubDisplayPrecisionIsPreservedOnBothAxes()
    {
        // Both components are in Unity units. This station displays as 000 degrees, 0.04 NM.
        var offset = plot.StationOffset(0.001, 1, BearingReference.GridNorth, 0);
        const double pixelsPerUnityUnit = 40 / 27.559496;

        Assert.That(offset.rightPixels, Is.EqualTo(0.001 * pixelsPerUnityUnit).Within(1e-12));
        Assert.That(offset.downPixels, Is.EqualTo(-pixelsPerUnityUnit).Within(1e-12));
    }

    [Test]
    public void ChangingPlotSizeScalesDistanceWithoutClampingToTheEdge()
    {
        var smallPlot = new PlotProjection(PlotScale.Fit(new[] { 4.0 }), 100);
        var (x, z) = Polar.Position(135, 8, 0);
        var (right, down) = smallPlot.StationOffset(x, z, BearingReference.GridNorth, 0);

        double distancePixels = Math.Sqrt(right * right + down * down);

        Assert.That(distancePixels, Is.EqualTo(160).Within(TolerancePixels));
    }
}
