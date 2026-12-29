using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using NUnit.Framework;
using static ExtendedFormationEditor.Core.BearingReference;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationPreviewTests
{
    [TestCase("", "3")]
    [TestCase("-", "3")]
    [TestCase("361", "3")]
    [TestCase("30", "")]
    [TestCase("30", "0")]
    [TestCase("30", "201")]
    public void InvalidInputKeepsLastPreviewButStillBlocksApply(string bearing, string range)
    {
        var draft = new CoordinateDraft(0, 55, 0);
        var preview = new StationPreview(draft, GridNorth, GridNorth, 0);
        draft.BearingText = "-90";
        draft.RangeText = "2,75";
        preview.Refresh(0);
        Assert.That(preview.Position, Is.EqualTo(Polar.Position(270, 2.75, 0)));

        draft.BearingText = bearing;
        draft.RangeText = range;
        preview.Refresh(0);

        Assert.That(preview.Position, Is.EqualTo(Polar.Position(270, 2.75, 0)));
        Assert.That(preview.Coordinates, Is.EqualTo((270.0, 2.75)));
        Assert.That(draft.TryGetTarget(0, out _), Is.False);

        draft.BearingText = "45";
        draft.RangeText = "3";
        preview.Refresh(0);
        Assert.That(preview.Position, Is.EqualTo(Polar.Position(45, 3, 0)));
    }

    [Test]
    public void ReadoutUsesPreciseTargetAtRoundingBoundaries()
    {
        var draft = new CoordinateDraft(0, 55, 0);
        var preview = new StationPreview(draft, GridNorth, GridNorth, 0);
        draft.TrySetTarget(359.5, 2.75);
        preview.Refresh(0);

        Assert.That(Polar.FormatBearing(preview.Coordinates.bearingDegrees), Is.EqualTo("000"));
        Assert.That(Polar.FormatRange(preview.Coordinates.rangeNm), Is.EqualTo("2.8"));
    }

    [Test]
    public void EquivalentNegativeBearingRestoresExactOriginalVector()
    {
        var (x, z) = Polar.Position(270.2, 2.76, 0);
        var draft = new CoordinateDraft(x, z, 0);
        var preview = new StationPreview(draft, RelativeToBow, RelativeToBow, 90);
        draft.BearingText = "45";
        preview.Refresh(90);
        draft.BearingText = "-90";
        preview.Refresh(90);

        Assert.That(preview.Position, Is.EqualTo((x, z)));
        Assert.That(draft.HasChanges, Is.False);
    }

    [TestCase(BearingReference.GridNorth, BearingReference.RelativeToBow)]
    [TestCase(BearingReference.RelativeToBow, BearingReference.GridNorth)]
    public void RangeOnlyEditMatchesApplyDuringTurn(
        BearingReference stored, BearingReference selected)
    {
        var (x, z) = Polar.Position(42.4, 2, 0);
        var draft = new CoordinateDraft(x, z, 0);
        var preview = new StationPreview(draft, stored, selected, 0);
        draft.RangeText = "3.5";
        double offset = Polar.FrameOffsetDegrees(stored, selected, 90);
        draft.FollowHeading(offset);
        preview.Refresh(90);

        Assert.That(draft.TryGetTarget(offset, out var target), Is.True);
        Assert.That(preview.Reference, Is.EqualTo(selected));
        Assert.That(preview.Position, Is.EqualTo(target));
        Assert.That(preview.Coordinates.bearingDegrees,
            Is.EqualTo(Polar.Wrap(42.4 + offset)).Within(0.00001));
        Assert.That(preview.RangeNm, Is.EqualTo(3.5).Within(1e-6));
    }

    [Test]
    public void TypedBearingStaysInSelectedFrameDuringTurn()
    {
        var draft = new CoordinateDraft(0, 55, -90);
        var preview = new StationPreview(draft, GridNorth, RelativeToBow, 90);
        draft.BearingText = "-45";
        draft.RangeText = "3";
        preview.Refresh(90);
        draft.FollowHeading(-180);
        preview.Refresh(180);

        Assert.That(preview.Position, Is.EqualTo(Polar.Position(315, 3, 0)));
        Assert.That(preview.Reference, Is.EqualTo(RelativeToBow));
    }
}
