using ExtendedFormationEditor.Core;
using NUnit.Framework;
using static ExtendedFormationEditor.Core.BearingReference;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationDragTests
{
    private readonly PlotProjection plot = new(PlotScale.Default, 200);

    [TestCase(BearingReference.GridNorth, 90, 0, -80, 0)]
    [TestCase(BearingReference.GridNorth, 180, 80, 0, 90)]
    [TestCase(BearingReference.RelativeToBow, 90, 0, -80, 270)]
    [TestCase(BearingReference.RelativeToBow, 359, 0, -80, 1)]
    [TestCase(BearingReference.RelativeToBow, 180, 0, 80, 0)]
    public void PointerUsesSelectedBearingFrame(BearingReference reference,
        double headingDegrees, double right, double down, double expectedBearing)
    {
        var target = plot.DragTarget(right, down, reference, headingDegrees);

        Assert.That(target.bearingDegrees, Is.EqualTo(expectedBearing).Within(1e-8));
        Assert.That(target.rangeNm, Is.EqualTo(2));
    }

    [TestCase(BearingReference.GridNorth, 0)]
    [TestCase(BearingReference.RelativeToBow, 187.4)]
    public void ReleasedDraftProjectsBackToUnsnappedPointer(
        BearingReference reference, double headingDegrees)
    {
        var draft = new StationDraft(0, 55, 0);
        var target = plot.DragTarget(-38.75, 62.125, reference, headingDegrees);
        Assert.That(draft.TrySetDragTarget(target.bearingDegrees, target.rangeNm), Is.True);
        Assert.That(draft.TryGetTarget(0, out var position), Is.True);

        var offset = plot.StationOffset(position.x, position.z, reference, headingDegrees);

        Assert.That(offset.rightPixels, Is.EqualTo(-38.75).Within(0.00001));
        Assert.That(offset.downPixels, Is.EqualTo(62.125).Within(0.00001));
    }

    [Test]
    public void OutsideRingPreservesDirectionAndLimitsRadius()
    {
        var target = plot.DragTarget(300, -300, GridNorth, 0);

        Assert.That(target.bearingDegrees, Is.EqualTo(45).Within(1e-8));
        Assert.That(target.rangeNm, Is.EqualTo(5));
    }

    [Test]
    public void LargePlotCannotExceedEditorLimit()
    {
        var largePlot = new PlotProjection(PlotScale.Fit(new[] { 200.0 }), 200);
        var target = largePlot.DragTarget(0, 150, GridNorth, 0);

        Assert.That(target.rangeNm, Is.EqualTo(200));
    }

    [TestCase(0, 0)]
    [TestCase(45, 201)]
    [TestCase(45, double.NaN)]
    [TestCase(double.PositiveInfinity, 2)]
    public void InvalidDropPreservesEarlierDraft(double bearingDegrees, double rangeNm)
    {
        var draft = new StationDraft(0, 55, 0) { BearingText = "-", RangeText = "1,5" };

        Assert.That(draft.TrySetDragTarget(bearingDegrees, rangeNm), Is.False);
        Assert.That(draft.BearingText, Is.EqualTo("-"));
        Assert.That(draft.RangeText, Is.EqualTo("1,5"));
    }

    [Test]
    public void DragWithinOriginalDisplayRoundingStillCountsAsAnEdit()
    {
        var (x, z) = Polar.Position(0, 2, 0);
        var draft = new StationDraft(x, z, 0);
        draft.TrySetDragTarget(359.8, 2.03);

        Assert.That(draft.BearingText, Is.EqualTo("000"));
        Assert.That(draft.RangeText, Is.EqualTo("2.0"));
        Assert.That(draft.HasChanges, Is.True);
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(359.8, 2.03, 0)));
    }

    [Test]
    public void EditingBearingKeepsTinyDraggedRangeAndIgnoresLaterFrameOffset()
    {
        var draft = new StationDraft(0, 55, -20);
        draft.TrySetDragTarget(45.2, 0.036);
        draft.BearingText = "-90";

        Assert.That(draft.RangeText, Is.EqualTo("0.0"));
        Assert.That(draft.TryGetTarget(-40, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(270, 0.036, 0)));
    }

    [Test]
    public void EditingRangeKeepsUnroundedDraggedBearingDuringTurn()
    {
        var draft = new StationDraft(0, 55, 45);
        draft.TrySetDragTarget(23.125, 3.12);
        draft.RangeText = "4,5";
        draft.FollowHeading(70);

        Assert.That(draft.TryGetTarget(70, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(23.125, 4.5, 0)));
    }
}
