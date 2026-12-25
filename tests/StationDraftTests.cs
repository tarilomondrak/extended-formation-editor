using ExtendedFormationEditor.Core;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationDraftTests
{
    private static StationDraft CreateDraft(double bearingDegrees, double rangeNm)
    {
        var (x, z) = Polar.Position(bearingDegrees, rangeNm, 0);

        return new StationDraft(x, z, frameOffsetDegrees: 0);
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
