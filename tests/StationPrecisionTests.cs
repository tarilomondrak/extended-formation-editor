using ExtendedFormationEditor.Core;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationPrecisionTests
{
    [TestCase(0)]
    [TestCase(45)]
    [TestCase(217.25)]
    public void BearingEditAcceptsMaximumRangeAfterFloatStorage(double bearingDegrees)
    {
        var (x, z) = Polar.Position(bearingDegrees, 200, 0);
        var draft = new StationDraft(x, z, 0) { BearingText = "90" };

        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(Polar.RangeNm(target.x, target.z), Is.EqualTo(200).Within(0.00003));
    }

    [TestCase(0)]
    [TestCase(200.001)]
    public void BearingEditRejectsInvalidStoredRange(double rangeNm)
    {
        var (x, z) = Polar.Position(0, rangeNm, 0);
        var draft = new StationDraft(x, z, 0) { BearingText = "90" };

        Assert.That(draft.TryGetTarget(0, out _), Is.False);
    }

    [TestCase("200.000001")]
    [TestCase("0")]
    [TestCase("invalid")]
    public void InvalidTypedRangeRemainsPendingAndBlocksApply(string text)
    {
        var draft = new StationDraft(0, 100, 0) { RangeText = text };

        Assert.That(draft.HasChanges, Is.True);
        Assert.That(draft.TryGetTarget(0, out _), Is.False);
    }

    [TestCase("2.8", "-270")]
    [TestCase("2.80", "90")]
    [TestCase("2,80", "090.0")]
    [TestCase(" 2.8 ", "90.00")]
    public void ReformattingDisplayedValuesPreservesExactVector(string range, string bearing)
    {
        var original = Polar.Position(89.8, 2.76, 0);
        var draft = new StationDraft(original.x, original.z, 0)
        {
            BearingText = bearing,
            RangeText = range
        };

        Assert.That(draft.HasChanges, Is.False);
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(target, Is.EqualTo(original));
    }

    [Test]
    public void FullTurnAndReformattedDisplayZeroPreserveShortNorthboundOffset()
    {
        var original = Polar.Position(359.8, 0.04, 0);
        var draft = new StationDraft(original.x, original.z, 0)
        {
            BearingText = "360",
            RangeText = "0,00"
        };

        Assert.That(draft.HasChanges, Is.False);
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(target, Is.EqualTo(original));
    }

    [Test]
    public void ReformattingRangeDuringBearingEditPreservesUnderlyingRange()
    {
        var (x, z) = Polar.Position(45, 2.76, 0);
        var draft = new StationDraft(x, z, 0) { RangeText = "2.80", BearingText = "90" };

        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(Polar.RangeNm(target.x, target.z), Is.EqualTo(2.76).Within(1e-6));
    }

    [Test]
    public void ExtraPrecisionIsAnEditEvenWhenItRoundsToTheSameDisplayValue()
    {
        var (x, z) = Polar.Position(45, 2.76, 0);
        var draft = new StationDraft(x, z, 0) { RangeText = "2.81" };

        Assert.That(draft.HasChanges, Is.True);
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(Polar.RangeNm(target.x, target.z), Is.EqualTo(2.81).Within(1e-6));
    }
}
