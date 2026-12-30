using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Plot;
using NUnit.Framework;
using static ExtendedFormationEditor.Core.BearingReference;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationDragTests
{
    private const double BearingToleranceDegrees = 1e-8;
    private const double OffsetTolerancePixels = 0.00001;

    private readonly PlotProjection plot = new(PlotScale.Default, 200);

    [TestCase(0, 0, false)]
    [TestCase(3, 3, false)]
    [TestCase(3, 4, true)]
    [TestCase(-5, 0, true)]
    public void ReleaseWithoutPreviewUsesFivePixelThreshold(float right, float down, bool moved)
    {
        var drag = new MarkerDrag(40, -80, GridNorth);
        drag.Update(right, down);

        Assert.That(drag.HasMoved, Is.EqualTo(moved));
    }

    [Test]
    public void FinalPointerDeltaPreservesGrabOffsetWithoutAPreview()
    {
        var drag = new MarkerDrag(30, -40, GridNorth);
        drag.Update(50, 40);

        var target = drag.Target(plot, 0, null);

        Assert.That(target.bearingDegrees, Is.EqualTo(90));
        Assert.That(target.rangeNm, Is.EqualTo(2));
    }

    [Test]
    public void ReturningToPressCancelsDropButDoesNotResetThreshold()
    {
        var drag = new MarkerDrag(40, -80, GridNorth);
        drag.Update(20, 0);
        drag.Update(0, 0);

        // Redraw the original draft without overlaying or committing a snapped target.
        Assert.That(drag.IsDragging, Is.True);
        Assert.That(drag.HasMoved, Is.False);
        drag.Update(1, 0);
        Assert.That(drag.HasMoved, Is.True);
    }

    [Test]
    public void ReleaseUsesLatestPointerHeadingScaleAndSnappingInsteadOfLastPreview()
    {
        var drag = new MarkerDrag(0, -40, RelativeToBow);
        var snapping = new StationSnapping();
        drag.Update(0, -40);
        Assert.That(drag.Target(plot, 0, snapping), Is.EqualTo((0d, 2d)));

        drag.Update(94, 40);
        snapping.Enabled = true;
        var resizedPlot = new PlotProjection(PlotScale.Default, 100);
        var target = drag.Target(resizedPlot, 100, snapping);

        // East is 350° relative to the bow, and 94 pixels is 4.7 NM after resizing.
        Assert.That(target, Is.EqualTo((0d, 5d)));
    }

    [Test]
    public void CentreDropDoesNotReplaceIncompleteDraftWithLastPreview()
    {
        var draft = new CoordinateDraft(0, 55, 0) { BearingText = "-" };
        var drag = new MarkerDrag(0, -80, GridNorth);
        drag.Update(40, 0);
        Assert.That(drag.Target(plot, 0, null).rangeNm, Is.Positive);

        drag.Update(0, 80);
        var target = drag.Target(plot, 0, new StationSnapping { Enabled = true });

        Assert.That(draft.TrySetTarget(target.bearingDegrees, target.rangeNm), Is.False);
        Assert.That(draft.BearingText, Is.EqualTo("-"));
    }

    [TestCase(BearingReference.GridNorth, 90, 0, -80, 0)]
    [TestCase(BearingReference.GridNorth, 180, 80, 0, 90)]
    [TestCase(BearingReference.RelativeToBow, 90, 0, -80, 270)]
    [TestCase(BearingReference.RelativeToBow, 359, 0, -80, 1)]
    [TestCase(BearingReference.RelativeToBow, 180, 0, 80, 0)]
    public void PointerUsesSelectedBearingFrame(BearingReference reference,
        double headingDegrees, double right, double down, double expectedBearing)
    {
        var target = plot.DragTarget(right, down, reference, headingDegrees);

        Assert.That(target.bearingDegrees,
            Is.EqualTo(expectedBearing).Within(BearingToleranceDegrees));
        Assert.That(target.rangeNm, Is.EqualTo(2));
    }

    [TestCase(BearingReference.GridNorth, 0)]
    [TestCase(BearingReference.RelativeToBow, 187.4)]
    public void ReleasedDraftProjectsBackToUnsnappedPointer(
        BearingReference reference, double headingDegrees)
    {
        var draft = new CoordinateDraft(0, 55, 0);
        var target = plot.DragTarget(-38.75, 62.125, reference, headingDegrees);
        Assert.That(draft.TrySetTarget(target.bearingDegrees, target.rangeNm), Is.True);
        Assert.That(draft.TryGetTarget(0, out var position), Is.True);

        var offset = plot.StationOffset(position.x, position.z, reference, headingDegrees);

        Assert.That(offset.rightPixels, Is.EqualTo(-38.75).Within(OffsetTolerancePixels));
        Assert.That(offset.downPixels, Is.EqualTo(62.125).Within(OffsetTolerancePixels));
    }

    [Test]
    public void OutsideRingPreservesDirectionAndLimitsRadius()
    {
        var target = plot.DragTarget(300, -300, GridNorth, 0);

        Assert.That(target.bearingDegrees, Is.EqualTo(45).Within(BearingToleranceDegrees));
        Assert.That(target.rangeNm, Is.EqualTo(5));
    }

    [Test]
    public void LargePlotCannotExceedEditorLimit()
    {
        var largePlot = new PlotProjection(PlotScale.Fit(new[] { 201.0 }), 200);
        var target = largePlot.DragTarget(0, 150, GridNorth, 0);

        Assert.That(target.rangeNm, Is.EqualTo(200));
    }

    [TestCase(0, 0)]
    [TestCase(45, 201)]
    [TestCase(45, double.NaN)]
    [TestCase(double.PositiveInfinity, 2)]
    public void InvalidDropPreservesEarlierDraft(double bearingDegrees, double rangeNm)
    {
        var draft = new CoordinateDraft(0, 55, 0) { BearingText = "-", RangeText = "1,5" };

        Assert.That(draft.TrySetTarget(bearingDegrees, rangeNm), Is.False);
        Assert.That(draft.BearingText, Is.EqualTo("-"));
        Assert.That(draft.RangeText, Is.EqualTo("1,5"));
    }

    [Test]
    public void DragWithinOriginalDisplayRoundingStillCountsAsAnEdit()
    {
        var (x, z) = Polar.Position(0, 2, 0);
        var draft = new CoordinateDraft(x, z, 0);
        draft.TrySetTarget(359.8, 2.03);

        Assert.That(draft.BearingText, Is.EqualTo("000"));
        Assert.That(draft.RangeText, Is.EqualTo("2.0"));
        Assert.That(draft.HasChanges, Is.True);
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(359.8, 2.03, 0)));
    }

    [Test]
    public void CorrectingInvalidRangeRetainsUnroundedDraggedBearing()
    {
        var draft = new CoordinateDraft(0, 55, 0);
        Assert.That(draft.TrySetTarget(23.125, 3.12), Is.True);

        draft.RangeText = "";
        Assert.That(draft.TryGetTarget(0, out _), Is.False);

        draft.RangeText = "4";
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(23.125, 4, 0)));
    }

    [Test]
    public void EditingBearingKeepsTinyDraggedRangeAndIgnoresLaterFrameOffset()
    {
        var draft = new CoordinateDraft(0, 55, -20);
        draft.TrySetTarget(45.2, 0.036);
        draft.BearingText = "-90";

        Assert.That(draft.RangeText, Is.EqualTo("0.04"));
        Assert.That(draft.TryGetTarget(-40, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(270, 0.036, 0)));
    }

    [Test]
    public void EditingRangeKeepsUnroundedDraggedBearingDuringTurn()
    {
        var draft = new CoordinateDraft(0, 55, 45);
        draft.TrySetTarget(23.125, 3.12);
        draft.RangeText = "4,5";
        draft.FollowHeading(70);

        Assert.That(draft.TryGetTarget(70, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(23.125, 4.5, 0)));
    }
}
