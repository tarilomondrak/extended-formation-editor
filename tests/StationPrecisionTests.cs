using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationPrecisionTests
{
    private const double RangeToleranceNm = 1e-6;

    // At 200 NM, storing coordinates as floats can introduce more absolute rounding error.
    private const double MaximumRangeToleranceNm = 0.00003;

    [TestCase(0)]
    [TestCase(45)]
    [TestCase(217.25)]
    public void BearingEditAcceptsMaximumRangeAfterFloatStorage(double bearingDegrees)
    {
        var (x, z) = Polar.Position(bearingDegrees, 200, 0);
        var draft = new CoordinateDraft(x, z, 0) { BearingText = "90" };

        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(Polar.RangeNm(target.x, target.z),
            Is.EqualTo(200).Within(MaximumRangeToleranceNm));
    }

    [TestCase(0)]
    [TestCase(200.001)]
    public void BearingEditRejectsInvalidStoredRange(double rangeNm)
    {
        var (x, z) = Polar.Position(0, rangeNm, 0);
        var draft = new CoordinateDraft(x, z, 0) { BearingText = "90" };

        Assert.That(draft.TryGetTarget(0, out _), Is.False);
    }

    [TestCase("200.000001")]
    [TestCase("0")]
    [TestCase("invalid")]
    public void InvalidTypedRangeRemainsPendingAndBlocksApply(string text)
    {
        var draft = new CoordinateDraft(0, 100, 0) { RangeText = text };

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
        var draft = new CoordinateDraft(original.x, original.z, 0)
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
        var original = Polar.Position(359.8, 0.004, 0);
        var draft = new CoordinateDraft(original.x, original.z, 0)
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
        var draft = new CoordinateDraft(x, z, 0) { RangeText = "2.80", BearingText = "90" };

        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(Polar.RangeNm(target.x, target.z),
            Is.EqualTo(2.76).Within(RangeToleranceNm));
    }

    [Test]
    public void ExtraPrecisionIsAnEditEvenWhenItRoundsToTheSameDisplayValue()
    {
        var (x, z) = Polar.Position(45, 2.76, 0);
        var draft = new CoordinateDraft(x, z, 0) { RangeText = "2.81" };

        Assert.That(draft.HasChanges, Is.True);
        Assert.That(draft.TryGetTarget(0, out var target), Is.True);
        Assert.That(Polar.RangeNm(target.x, target.z),
            Is.EqualTo(2.81).Within(RangeToleranceNm));
    }
}
