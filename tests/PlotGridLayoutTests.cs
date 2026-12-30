using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Plot;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class PlotGridLayoutTests
{

    // Expected intervals for each range step, including the five-ring fallback.
    [TestCase(0.5, 0.5, 0.1, 0.1, 0.1, 0.1)]
    [TestCase(1, 0.5, 1, 0.2, 0.2, 0.2)]
    [TestCase(2, 0.5, 1, 2, 0.4, 0.4)]
    [TestCase(5, 0.5, 1, 2, 5, 1)]
    [TestCase(10, 1, 1, 2, 5, 10)]
    [TestCase(20, 2, 2, 2, 5, 10)]
    [TestCase(50, 5, 5, 10, 5, 10)]
    [TestCase(100, 10, 10, 10, 10, 10)]
    [TestCase(200, 20, 20, 20, 20, 20)]
    [TestCase(500, 50, 50, 50, 50, 50)]
    public void RingSpacingFollowsZoomAndSnapStep(double radiusNm, params double[] intervalsNm)
    {
        var scale = PlotScale.AtLeast(radiusNm);
        var snapping = new StationSnapping { Enabled = true };
        Assert.That(intervalsNm, Has.Length.EqualTo(StationSnapping.RangeStepsNm.Count));

        for (int index = 0; index < intervalsNm.Length; index++)
        {
            snapping.RangeStepNm = StationSnapping.RangeStepsNm[index];
            var grid = new PlotGridLayout(scale, snapping, BearingReference.GridNorth);

            Assert.That(grid.RingIntervalNm, Is.EqualTo(intervalsNm[index]));
            Assert.That(grid.RingCount, Is.InRange(1, 10));
            Assert.That(grid.RingRadiusFraction(grid.RingCount - 1), Is.EqualTo(1));
        }
    }

    [Test]
    public void PartialIntervalEndsAtBoundaryWithoutStretchingInnerRings()
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = 2 };
        var grid = new PlotGridLayout(PlotScale.Default, snapping, BearingReference.GridNorth);

        Assert.That(grid.RingCount, Is.EqualTo(3));
        Assert.That(grid.RingRadiusFraction(0), Is.EqualTo(0.4));
        Assert.That(grid.RingRadiusFraction(1), Is.EqualTo(0.8));
        Assert.That(grid.RingRadiusFraction(2), Is.EqualTo(1));
        Assert.That(grid.IsRingDashed(0), Is.False);
        Assert.That(grid.IsRingDashed(1), Is.False);
        Assert.That(grid.IsRingDashed(2), Is.True);
    }

    [TestCase(0.5, 10)]
    [TestCase(1, 5)]
    [TestCase(5, 1)]
    public void CompleteRingsAlternateOnlyOnDenseGrids(double stepNm, int count)
    {
        var snapping = new StationSnapping { Enabled = true, RangeStepNm = stepNm };
        var grid = new PlotGridLayout(PlotScale.Default, snapping, BearingReference.GridNorth);

        Assert.That(grid.RingCount, Is.EqualTo(count));
        for (int index = 0; index < count; index++)
        {
            bool dashed = count == 10 && (index + 1) % 2 == 1;
            Assert.That(grid.IsRingDashed(index), Is.EqualTo(dashed));
        }

        Assert.That(grid.IsRingDashed(count - 1), Is.False);
    }

    [TestCaseSource(typeof(StationSnapping), nameof(StationSnapping.BearingStepsDegrees))]
    public void OnlyIntermediateFifteenDegreeSpokesAreDashed(int stepDegrees)
    {
        var snapping = new StationSnapping { Enabled = true, BearingStepDegrees = stepDegrees };
        var grid = new PlotGridLayout(PlotScale.Default, snapping, BearingReference.RelativeToBow);

        for (int index = 0; index < grid.DiameterCount; index++)
        {
            double bearing = grid.SpokeBearingDegrees(index, 350);
            bool principal = bearing == 350 || bearing == 80;
            bool dashed = grid.SpokeIntervalDegrees == 15 && (bearing + 10) % 30 != 0;

            Assert.That(grid.IsPrincipalSpoke(index), Is.EqualTo(principal));
            Assert.That(grid.IsSpokeDashed(index), Is.EqualTo(dashed));
        }
    }

    [TestCase(0.1, 0.02)]
    [TestCase(0.2, 0.04)]
    [TestCase(5, 1)]
    public void DisabledSnappingUsesDefaultSpacingRegardlessOfPreferences(
        double radiusNm, double intervalNm)
    {
        var snapping = new StationSnapping { RangeStepNm = 0.5, BearingStepDegrees = 90 };
        var scale = PlotScale.AtLeast(radiusNm);
        var grid = new PlotGridLayout(scale, snapping, BearingReference.GridNorth);

        Assert.That(grid.RingCount, Is.EqualTo(5));
        Assert.That(grid.RingIntervalNm, Is.EqualTo(intervalNm));
        Assert.That(grid.SpokeIntervalDegrees, Is.EqualTo(30));
        Assert.That(grid.IsRingDashed(4), Is.False);
        Assert.That(grid.IsPrincipalSpoke(3), Is.True);
        Assert.That(grid.IsSpokeDashed(3), Is.False);
    }

    [TestCase(5, 15)]
    [TestCase(10, 30)]
    [TestCase(15, 15)]
    [TestCase(30, 30)]
    [TestCase(45, 45)]
    [TestCase(90, 90)]
    public void SpokesPreservePrincipalAxes(int stepDegrees, int intervalDegrees)
    {
        var snapping = new StationSnapping { Enabled = true, BearingStepDegrees = stepDegrees };
        var grid = new PlotGridLayout(PlotScale.Default, snapping, BearingReference.GridNorth);

        Assert.That(grid.SpokeIntervalDegrees, Is.EqualTo(intervalDegrees));
        Assert.That(grid.DiameterCount, Is.EqualTo(180 / intervalDegrees));
        Assert.That(grid.SpokeBearingDegrees(grid.DiameterCount / 2, 37), Is.EqualTo(90));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void BowRelativeSpokesFollowHeadingAcrossNorth(bool enabled)
    {
        var snapping = new StationSnapping { Enabled = enabled };
        var grid = new PlotGridLayout(PlotScale.Default, snapping, BearingReference.RelativeToBow);

        Assert.That(grid.SpokeBearingDegrees(0, 350), Is.EqualTo(350));
        Assert.That(grid.SpokeBearingDegrees(1, 350), Is.EqualTo(20));
        Assert.That(grid.SpokeBearingDegrees(1, 10), Is.EqualTo(40));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void GridNorthSpokesIgnoreHeading(bool enabled)
    {
        var snapping = new StationSnapping { Enabled = enabled };
        var grid = new PlotGridLayout(PlotScale.Default, snapping, BearingReference.GridNorth);

        Assert.That(grid.SpokeBearingDegrees(0, 350), Is.Zero);
        Assert.That(grid.SpokeBearingDegrees(0, 10), Is.Zero);
    }
}
