using ExtendedFormationEditor.Core;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class CoordinateDraftTests
{
    private static CoordinateDraft CreateDraft(double bearingDegrees, double rangeNm)
    {
        var (x, z) = Polar.Position(bearingDegrees, rangeNm, 0);

        return new CoordinateDraft(x, z, frameOffsetDegrees: 0);
    }

    [Test]
    public void ReplacingTargetKeepsLatestPrecisionEvenWhenDisplayIsUnchanged()
    {
        var draft = CreateDraft(90, 2);
        Assert.That(draft.TrySetTarget(359.75, 4.01), Is.True);
        Assert.That(draft.TrySetTarget(360.125, 4.02), Is.True);

        draft.FollowHeading(30);

        Assert.That(draft.BearingText, Is.EqualTo("000"));
        Assert.That(draft.RangeText, Is.EqualTo("4.0"));
        Assert.That(draft.TryGetTarget(30, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(0.125, 4.02, 0)));
    }

    [TestCase(double.NaN, 5)]
    [TestCase(90, 0)]
    public void InvalidReplacementPreservesBothPreciseCoordinates(
        double bearingDegrees, double rangeNm)
    {
        var draft = CreateDraft(90, 2);
        Assert.That(draft.TrySetTarget(51.375, 4.028), Is.True);

        Assert.That(draft.TrySetTarget(bearingDegrees, rangeNm), Is.False);
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(51.375, 4.028, 0)));
    }

    [Test]
    public void HeadingChangesUpdateUntouchedBearingWithoutCreatingAnOrder()
    {
        var draft = CreateDraft(350, 2);
        draft.FollowHeading(20);

        Assert.That(draft.BearingText, Is.EqualTo("010"));
        Assert.That(draft.HasChanges, Is.False);
    }

    [Test]
    public void HeadingChangesDoNotOverwritePendingInput()
    {
        var draft = CreateDraft(350, 2);
        draft.BearingText = "";
        draft.FollowHeading(20);

        Assert.That(draft.BearingText, Is.Empty);
        Assert.That(draft.HasChanges, Is.True);
        Assert.That(draft.TryGetTarget(20, out _), Is.False);
    }

    [Test]
    public void NegativeRightAnglePlacesStationToPortInBowRelativeFrame()
    {
        var draft = CreateDraft(0, 2);
        draft.BearingText = "-90";

        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(target.x, Is.EqualTo(-55.118992f).Within(1e-5));
        Assert.That(target.z, Is.EqualTo(0).Within(1e-5));
    }

    [Test]
    public void BearingEditPreservesPositiveRangeDisplayedAsZero()
    {
        var draft = CreateDraft(90, 0.04);
        draft.BearingText = "180";

        Assert.That(draft.RangeText, Is.EqualTo("0.0"));
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(Polar.RangeNm(target.x, target.z), Is.EqualTo(0.04).Within(1e-6));
    }

    [TestCase("0")]
    [TestCase("360")]
    public void ExplicitNorthOverridesOriginalBearingEvenAfterHeadingChange(string bearing)
    {
        var draft = CreateDraft(90, 2);
        draft.BearingText = bearing;
        draft.RangeText = "3";

        Assert.That(draft.TryGetTarget(45, out var target), Is.True);
        Assert.That(target, Is.EqualTo(Polar.Position(0, 3, 0)));
    }

    [Test]
    public void RestoringDisplayedValuesClearsPendingChanges()
    {
        var draft = CreateDraft(90, 2.76);
        draft.RangeText = "3";
        Assert.That(draft.HasChanges, Is.True);

        draft.RangeText = "2.8";
        Assert.That(draft.HasChanges, Is.False);
    }
}
