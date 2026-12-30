using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Plot;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationSnappingTests
{
    private readonly PlotProjection plot = new(PlotScale.Default, 200);

    [Test]
    public void DefaultsLeaveFullPrecisionUntouched()
    {
        var snapping = new StationSnapping();
        var free = plot.DragTarget(43, -72, BearingReference.GridNorth, 0);
        var target = plot.DragTarget(43, -72, BearingReference.GridNorth, 0, snapping);

        Assert.That(snapping.Enabled, Is.False);
        Assert.That(snapping.BearingStepDegrees, Is.EqualTo(30));
        Assert.That(snapping.RangeStepNm, Is.EqualTo(1));
        Assert.That(target, Is.EqualTo(free));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CopiedPreferencesKeepBothStepsWithoutLinkingPlots(bool enabled)
    {
        var previous = new StationSnapping
        {
            Enabled = enabled,
            BearingStepDegrees = 15,
            RangeStepNm = 0.5
        };

        var current = previous.Copy();
        previous.Enabled = !enabled;
        previous.BearingStepDegrees = 90;
        previous.RangeStepNm = 5;

        Assert.That(current.Enabled, Is.EqualTo(enabled));
        Assert.That(current.BearingStepDegrees, Is.EqualTo(15));
        Assert.That(current.RangeStepNm, Is.EqualTo(0.5));
    }

    [TestCase(32, 2.12, 30, 2)]
    [TestCase(32.5, 2.25, 35, 2.5)]
    [TestCase(357.5, 2.75, 0, 3)]
    [TestCase(359, 0.01, 0, 0.5)]
    [TestCase(-2.5, 0.25, 0, 0.5)]
    [TestCase(-8, 1.49, 350, 1.5)]
    public void RoundsClockwiseAndOutwardAtTies(
        double bearing, double range, double expectedBearing, double expectedRange)
    {
        var snapping = new StationSnapping
        {
            Enabled = true,
            BearingStepDegrees = 5,
            RangeStepNm = 0.5
        };
        var target = snapping.Snap(bearing, range, 5);

        Assert.That(target, Is.EqualTo((expectedBearing, expectedRange)));
    }

    [TestCase(2, 4)]
    [TestCase(5, 5)]
    [TestCase(10, 5)]
    public void DropsBeyondThePlotRespectTheLastReachableIncrement(double step, double expected)
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = step };
        var target = plot.DragTarget(800, 0, BearingReference.GridNorth, 0, snapping);

        Assert.That(target.rangeNm, Is.EqualTo(expected));
    }

    [TestCase(0.5)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(5)]
    [TestCase(10)]
    public void ExpandedPlotCanReachBothSnapTargets(double stepNm)
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = stepNm };
        var scale = PlotScale.AtLeast(0.5).WithMinimumRadius(snapping.MinimumPlotRadiusNm);
        var projection = new PlotProjection(scale, 200);
        var inner = projection.DragTarget(90, 0, BearingReference.GridNorth, 0, snapping);
        var outer = projection.DragTarget(200, 0, BearingReference.GridNorth, 0, snapping);

        Assert.That(inner.rangeNm, Is.EqualTo(stepNm));
        Assert.That(outer.rangeNm, Is.EqualTo(2 * stepNm));
    }

    [Test]
    public void OversizedIncrementKeepsFreeRangeButStillSnapsBearing()
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = 10 };

        Assert.That(snapping.Snap(38, 2.123, 5), Is.EqualTo((30.0, 2.123)));
    }

    [TestCase(20, 10, 10, 5)]
    [TestCase(10, 5, 5, 2)]
    [TestCase(5, 2, 2, 1)]
    [TestCase(2, 1, 1, 0.5)]
    [TestCase(1, 0.5, 1, 0.5)]
    [TestCase(20, 1, 10, 1)]
    public void ZoomPreviewKeepsTwoTargetsWithoutChangingPreferences(
        double radiusNm, double stepNm, double expectedRadiusNm, double expectedStepNm)
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = stepNm };
        var next = snapping.PlanZoomIn(PlotScale.AtLeast(radiusNm), 0.25);

        Assert.That(next.scale.RadiusNm, Is.EqualTo(expectedRadiusNm));
        Assert.That(next.rangeStepNm, Is.EqualTo(expectedStepNm));
        Assert.That(snapping.RangeStepNm, Is.EqualTo(stepNm));
    }

    [Test]
    public void StationBlockingZoomAlsoPreventsStepReduction()
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = 5 };
        var scale = PlotScale.AtLeast(10);

        Assert.That(snapping.PlanZoomIn(scale, 5.01), Is.EqualTo((scale, 5.0)));
    }

    [Test]
    public void DisabledSnappingAllowsSmallestPlotWithoutChangingStep()
    {
        var snapping = new StationSnapping { RangeStepNm = 10 };
        var next = snapping.PlanZoomIn(PlotScale.AtLeast(0.2), 0.1);

        Assert.That(next.scale.RadiusNm, Is.EqualTo(0.1));
        Assert.That(next.rangeStepNm, Is.EqualTo(10));
    }

    [Test]
    public void RepeatedPreviewsUseThePointerRatherThanThePreviousSnap()
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = 0.5 };
        var first = plot.DragTarget(89, 0, BearingReference.GridNorth, 0, snapping);
        var next = plot.DragTarget(90, 0, BearingReference.GridNorth, 0, snapping);
        var back = plot.DragTarget(89, 0, BearingReference.GridNorth, 0, snapping);

        Assert.That(first.rangeNm, Is.EqualTo(2));
        Assert.That(next.rangeNm, Is.EqualTo(2.5));
        Assert.That(back, Is.EqualTo(first));
    }

    [Test]
    public void CentreRemainsAnInvalidDrop()
    {
        var snapping = new StationSnapping { Enabled = true };
        var target = plot.DragTarget(0, 0, BearingReference.RelativeToBow, 37, snapping);

        Assert.That(target.rangeNm, Is.Zero);
    }

    [Test]
    public void LargePlotStillEnforcesOrderLimit()
    {
        var largePlot = new PlotProjection(PlotScale.Fit(new[] { 201.0 }), 200);
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = 10 };
        var target = largePlot.DragTarget(200, 0, BearingReference.GridNorth, 0, snapping);

        Assert.That(target.rangeNm, Is.EqualTo(200));
    }

    [TestCase(BearingReference.GridNorth, 37, 90)]
    [TestCase(BearingReference.RelativeToBow, 37, 60)]
    [TestCase(BearingReference.RelativeToBow, 50, 45)]
    public void SnapsInTheSelectedFrame(BearingReference reference, double heading, double expected)
    {
        var snapping = new StationSnapping { Enabled = true, BearingStepDegrees = 15 };
        var target = plot.DragTarget(80, 0, reference, heading, snapping);

        Assert.That(target, Is.EqualTo((expected, 2.0)));
    }
}
