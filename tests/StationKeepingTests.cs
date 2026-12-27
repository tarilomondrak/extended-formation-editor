using ExtendedFormationEditor.Core;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class StationKeepingTests
{
    private static readonly double[] HeadingsDegrees = { 0, 359.9, 0.1, 90, 217.25 };
    private const double OriginalBearingDegrees = 37.5;
    private const double OriginalRangeNm = 2.123456;
    private const double PreservedRangeToleranceNm = 1e-6;
    private const double EditedRangeToleranceNm = 1e-5;
    private const double BearingToleranceDegrees = 1e-5;

    private readonly (float x, float z) original =
        Polar.Position(OriginalBearingDegrees, OriginalRangeNm, frameOffsetDegrees: 0);

    [Test]
    public void UneditedStationPreservesGridBearingAndRange(
        [Values] BearingReference stored,
        [Values] BearingReference selected,
        [ValueSource(nameof(HeadingsDegrees))] double headingDegrees)
    {
        double offsetDegrees = Polar.FrameOffsetDegrees(stored, selected, headingDegrees);
        var converted = Polar.CalculateEditedPosition(
            original.x, original.z, offsetDegrees, null, null, out _);

        AssertGridBearingUnchanged(converted, stored, selected, headingDegrees);
        Assert.That(Polar.RangeNm(converted.x, converted.z),
            Is.EqualTo(OriginalRangeNm).Within(PreservedRangeToleranceNm));

        if (stored == selected)
        {
            Assert.That(converted, Is.EqualTo(original), "An untouched vector must stay exact");
        }
    }

    [Test]
    public void RangeEditPreservesGridBearing(
        [Values] BearingReference stored,
        [Values] BearingReference selected,
        [ValueSource(nameof(HeadingsDegrees))] double headingDegrees)
    {
        double offsetDegrees = Polar.FrameOffsetDegrees(stored, selected, headingDegrees);
        var resized = Polar.CalculateEditedPosition(
            original.x, original.z, offsetDegrees, null, rangeNm: 5, out _);

        AssertGridBearingUnchanged(resized, stored, selected, headingDegrees);
        Assert.That(Polar.RangeNm(resized.x, resized.z),
            Is.EqualTo(5).Within(EditedRangeToleranceNm));
    }

    [Test]
    public void BearingEditUsesSelectedFrameAndPreservesRange(
        [Values] BearingReference stored,
        [Values] BearingReference selected,
        [ValueSource(nameof(HeadingsDegrees))] double headingDegrees)
    {
        double offsetDegrees = Polar.FrameOffsetDegrees(stored, selected, headingDegrees);
        var aimed = Polar.CalculateEditedPosition(
            original.x, original.z, offsetDegrees, bearingDegrees: 45, rangeNm: null, out _);

        Assert.That(Polar.BearingDegrees(aimed.x, aimed.z, 0),
            Is.EqualTo(45).Within(BearingToleranceDegrees));
        Assert.That(Polar.RangeNm(aimed.x, aimed.z),
            Is.EqualTo(OriginalRangeNm).Within(PreservedRangeToleranceNm));
    }

    private static void AssertGridBearingUnchanged(
        (float x, float z) position,
        BearingReference stored, BearingReference selected, double headingDegrees)
    {
        // Only bow-relative vectors need the leader's heading added to recover grid north.
        double originalZero = stored == BearingReference.RelativeToBow ? headingDegrees : 0;
        double selectedZero = selected == BearingReference.RelativeToBow ? headingDegrees : 0;
        double expectedDegrees = Polar.Wrap(OriginalBearingDegrees + originalZero);
        double actualDegrees = Polar.BearingDegrees(position.x, position.z, selectedZero);

        Assert.That(actualDegrees,
            Is.EqualTo(expectedDegrees).Within(BearingToleranceDegrees), "Grid bearing");
    }
}
