using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Plot;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class PlotScaleTests
{
    [TestCase(0.001, 0.1)]
    [TestCase(0.08, 0.1)]
    [TestCase(0.0801, 0.2)]
    [TestCase(0.16, 0.2)]
    [TestCase(0.1601, 0.5)]
    [TestCase(0.4, 0.5)]
    [TestCase(0.5, 1)]
    [TestCase(0.5001, 1)]
    [TestCase(1.6, 2)]
    [TestCase(4, 5)]
    [TestCase(4.0001, 10)]
    [TestCase(5, 10)]
    [TestCase(5.0001, 10)]
    [TestCase(7.5, 10)]
    [TestCase(16, 20)]
    [TestCase(38, 50)]
    [TestCase(80, 100)]
    [TestCase(160, 200)]
    [TestCase(200, 500)]
    [TestCase(201, 500)]
    public void FitsFarthestStationWithinEightyPercentOfRadius(double farthestNm, double radiusNm)
    {
        var scale = PlotScale.Fit(new[] { 0, farthestNm, farthestNm / 2 });

        Assert.That(scale.RadiusNm, Is.EqualTo(radiusNm));
    }

    [TestCase(0, 5)]
    [TestCase(1, 5)]
    [TestCase(4.9, 5)]
    [TestCase(5.0000001, 5)]
    [TestCase(5.01, 10)]
    [TestCase(9, 20)]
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

    [TestCase(0.1, 0.2)]
    [TestCase(0.2, 0.5)]
    [TestCase(0.5, 1)]
    [TestCase(1, 2)]
    [TestCase(2, 5)]
    [TestCase(5, 10)]
    [TestCase(10, 20)]
    [TestCase(20, 50)]
    [TestCase(50, 100)]
    [TestCase(100, 200)]
    public void ManualZoomStepsBetweenAdjacentScales(double innerNm, double outerNm)
    {
        var scale = PlotScale.AtLeast(innerNm);
        var expanded = scale.ZoomOut();

        Assert.That(expanded.RadiusNm, Is.EqualTo(outerNm));
        Assert.That(expanded.ZoomIn(innerNm).RadiusNm, Is.EqualTo(innerNm));
    }

    [TestCase(5.0000001, 5)]
    [TestCase(5.0001, 10)]
    [TestCase(12, 10)]
    public void ZoomInChecksTheFarthestPreview(double farthestNm, double expectedNm)
    {
        var scale = PlotScale.Default.ZoomOut();

        Assert.That(scale.ZoomIn(farthestNm).RadiusNm, Is.EqualTo(expectedNm));
    }

    [Test]
    public void ManualZoomStopsAtBothLimits()
    {
        var smallest = PlotScale.AtLeast(0.1);
        var largest = PlotScale.AtLeast(200);

        Assert.That(smallest.ZoomIn(0).RadiusNm, Is.EqualTo(0.1));
        Assert.That(largest.ZoomOut().RadiusNm, Is.EqualTo(200));
    }

    [TestCase(0.5, 1)]
    [TestCase(1, 2)]
    [TestCase(2, 5)]
    [TestCase(5, 10)]
    [TestCase(10, 20)]
    public void TwoSnapTargetsFitWithoutExtraClearance(double stepNm, double expectedRadiusNm)
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = stepNm };
        double minimumNm = snapping.MinimumPlotRadiusNm;
        var scale = PlotScale.Fit(new[] { 0.1 }).WithMinimumRadius(minimumNm);

        Assert.That(scale.RadiusNm, Is.EqualTo(expectedRadiusNm));
        var next = snapping.PlanZoomIn(scale.ZoomOut(), 0.1);
        Assert.That(next.scale.RadiusNm, Is.EqualTo(expectedRadiusNm));
        Assert.That(next.rangeStepNm, Is.EqualTo(stepNm));
    }

    [Test]
    public void ReducingOrDisablingSnappingDoesNotShrinkTheView()
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = 10 };
        var scale = PlotScale.Default.WithMinimumRadius(snapping.MinimumPlotRadiusNm);
        Assert.That(scale.RadiusNm, Is.EqualTo(20));

        snapping.RangeStepNm = 5;
        Assert.That(scale.WithMinimumRadius(snapping.MinimumPlotRadiusNm), Is.SameAs(scale));
        var closer = snapping.PlanZoomIn(scale, 1).scale;
        Assert.That(closer.RadiusNm, Is.EqualTo(10));

        snapping.Enabled = false;
        Assert.That(closer.WithMinimumRadius(snapping.MinimumPlotRadiusNm), Is.SameAs(closer));
        Assert.That(snapping.PlanZoomIn(closer, 1).scale.RadiusNm, Is.EqualTo(5));
    }

    [Test]
    public void AutomaticClearanceDoesNotPreventManualZoomToTheOuterRing()
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = 5 };
        double minimumNm = snapping.MinimumPlotRadiusNm;
        var fitted = PlotScale.Fit(new[] { 10.0 }).WithMinimumRadius(minimumNm);

        Assert.That(fitted.RadiusNm, Is.EqualTo(20));
        Assert.That(snapping.PlanZoomIn(fitted, 10).scale.RadiusNm, Is.EqualTo(10));
        Assert.That(snapping.PlanZoomIn(fitted, 11).scale, Is.SameAs(fitted));
    }

    [TestCase(-1)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void RejectsInvalidRanges(double rangeNm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PlotScale.Fit(new[] { rangeNm }));
    }
}
