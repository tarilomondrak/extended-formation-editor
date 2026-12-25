using System;
using ExtendedFormationEditor.Core;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class PlotScaleTests
{
    [TestCase(0.001, 0.5)]
    [TestCase(0.4, 0.5)]
    [TestCase(0.41, 1)]
    [TestCase(1.6, 2)]
    [TestCase(4, 5)]
    [TestCase(4.0001, 10)]
    [TestCase(7.5, 10)]
    [TestCase(16, 20)]
    [TestCase(38, 50)]
    [TestCase(80, 100)]
    [TestCase(160, 200)]
    [TestCase(200, 500)]
    public void FitsFarthestStationWithOneRingOfClearance(double farthestNm, double radiusNm)
    {
        var scale = PlotScale.Fit(new[] { 0, farthestNm, farthestNm / 2 });

        Assert.That(scale.RadiusNm, Is.EqualTo(radiusNm));
        Assert.That(scale.RingIntervalNm, Is.EqualTo(radiusNm / 5));
    }

    [TestCase(0, 5)]
    [TestCase(1, 5)]
    [TestCase(4.9, 5)]
    [TestCase(5.0000001, 5)]
    [TestCase(5.01, 10)]
    [TestCase(12, 20)]
    public void LeavingAFieldOnlyExpandsForOffPlotStations(double rangeNm, double radiusNm)
    {
        var scale = PlotScale.Default.ExpandToInclude(rangeNm);

        Assert.That(scale.RadiusNm, Is.EqualTo(radiusNm));
    }

    [Test]
    public void ReducingRangeKeepsExpandedScaleUntilReload()
    {
        var expanded = PlotScale.Default.ExpandToInclude(12);

        Assert.That(expanded.ExpandToInclude(1).RadiusNm, Is.EqualTo(20));
        Assert.That(PlotScale.Fit(new[] { 1.0 }).RadiusNm, Is.EqualTo(2));
    }

    [Test]
    public void EmptyAndLeaderOnlyFormationsUseTheSameDefaultGrid()
    {
        Assert.That(PlotScale.Fit(Array.Empty<double>()).RadiusNm, Is.EqualTo(5));
        Assert.That(PlotScale.Fit(new[] { 0.0 }).RadiusNm, Is.EqualTo(5));
    }

    [Test]
    public void FloatStorageDoesNotPushAStationOntoTheNextScale()
    {
        for (int bearingDegrees = 0; bearingDegrees < 360; bearingDegrees++)
        {
            var (x, z) = Polar.Position(bearingDegrees, 4, 0);
            var scale = PlotScale.Fit(new[] { Polar.RangeNm(x, z) });

            Assert.That(scale.RadiusNm, Is.EqualTo(5), $"Bearing: {bearingDegrees}");
        }
    }

    [TestCase(-1)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void RejectsInvalidRanges(double rangeNm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PlotScale.Fit(new[] { rangeNm }));
    }
}
