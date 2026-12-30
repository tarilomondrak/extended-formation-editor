using ExtendedFormationEditor.Core;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class PolarTests
{
    [TestCase(0, 0, 0, 0)]
    [TestCase(0, 1.5, 0, 1.5)]
    [TestCase(-3, 4, 323.130102, 5)]
    [TestCase(0.001, -0.001, 135, 0.001414214)]
    [TestCase(200, 0, 90, 200)]
    public void NauticalMileOffsetsPreserveDirectionAndRange(
        double xNm, double zNm, double bearingDegrees, double rangeNm)
    {
        var (x, z) = Polar.FromNauticalMiles(xNm, zNm);
        var offset = Polar.BowOffsetNm(bearingDegrees, rangeNm);

        Assert.That(offset.starboardNm, Is.EqualTo(xNm).Within(0.00001));
        Assert.That(offset.aheadNm, Is.EqualTo(zNm).Within(0.00001));

        Assert.That(Polar.RangeNm(x, z), Is.EqualTo(rangeNm).Within(0.00001));
        Assert.That(Polar.BearingDegrees(x, z, 0), Is.EqualTo(bearingDegrees).Within(0.00001));
    }

    [TestCase(44.49, "044")]
    [TestCase(44.5, "045")]
    [TestCase(359.6, "000")]
    public void BearingRoundsToThreeDigitsAndWrapsAtNorth(double degrees, string expected)
    {
        Assert.That(Polar.FormatBearing(degrees), Is.EqualTo(expected));
    }

    [TestCase(0, "000")]
    [TestCase(30, "030")]
    [TestCase(179.5, "180")]
    [TestCase(180, "180")]
    [TestCase(180.5, "-179")]
    [TestCase(270, "-090")]
    [TestCase(330, "-030")]
    [TestCase(359, "-001")]
    [TestCase(359.5, "000")]
    [TestCase(-45, "-045")]
    public void BowBearingsShowPortAsNegative(double degrees, string expected)
    {
        Assert.That(Polar.FormatBearing(degrees, BearingReference.RelativeToBow), Is.EqualTo(expected));
    }

    [Test]
    public void CompassBearingsStayUnsigned()
    {
        Assert.That(Polar.FormatBearing(270), Is.EqualTo("270"));
        Assert.That(Polar.FormatBearing(330, BearingReference.GridNorth), Is.EqualTo("330"));
    }

    [TestCase(2.0, "2.0")]
    [TestCase(2.74, "2.7")]
    [TestCase(2.75, "2.8")]
    [TestCase(1.05, "1.1")]
    [TestCase(1, "1.0")]
    [TestCase(0.995, "1.0")]
    [TestCase(0.994, "0.99")]
    [TestCase(0.1, "0.10")]
    [TestCase(0.045, "0.05")]
    [TestCase(0.04, "0.04")]
    [TestCase(0.004, "0.00")]
    public void RangeShowsHundredthsBelowOneNauticalMile(double rangeNm, string expected)
    {
        Assert.That(Polar.FormatRange(rangeNm), Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("-")]
    [TestCase("--30")]
    [TestCase("-360.01")]
    [TestCase("NaN")]
    [TestCase("Infinity")]
    [TestCase("1.2.3")]
    [TestCase("1e2")]
    [TestCase("361")]
    public void RejectsInvalidBearing(string text)
    {
        Assert.That(Polar.TryParseBearing(text, out _), Is.False);
    }

    [TestCase("-1", 359)]
    [TestCase("-30", 330)]
    [TestCase("-90", 270)]
    [TestCase("-22,5", 337.5)]
    [TestCase("-180", 180)]
    [TestCase("-360", 0)]
    [TestCase("360", 0)]
    public void SignedBearingUsesClockwiseCompassDegrees(string text, double expectedDegrees)
    {
        Assert.That(Polar.TryParseBearing(text, out double degrees), Is.True);
        Assert.That(degrees, Is.EqualTo(expectedDegrees));
    }

    [TestCase("-1")]
    [TestCase("0")]
    [TestCase("201")]
    public void RejectsOutOfBoundsRange(string text)
    {
        Assert.That(Polar.TryParseRange(text, out _), Is.False);
    }

    [Test]
    public void AcceptsDecimalCommaInRange()
    {
        Assert.That(Polar.TryParseRange("2,75", out double rangeNm), Is.True);
        Assert.That(rangeNm, Is.EqualTo(2.75));
    }

    [TestCase(BearingReference.RelativeToBow, BearingReference.GridNorth, 90)]
    [TestCase(BearingReference.GridNorth, BearingReference.RelativeToBow, -90)]
    public void FrameOffsetUsesLeaderHeading(
        BearingReference stored, BearingReference selected,
        double expectedDegrees)
    {
        double offsetDegrees = Polar.FrameOffsetDegrees(stored, selected, headingDegrees: 90);

        Assert.That(offsetDegrees, Is.EqualTo(expectedDegrees));
    }

    [Test]
    public void EastIsAheadOfAnEastboundLeader()
    {
        var position = Polar.Position(bearingDegrees: 90, rangeNm: 2, frameOffsetDegrees: 90);

        Assert.That(position, Is.EqualTo((0f, 55.118992f)));
    }

    [Test]
    public void AheadOfAnEastboundLeaderIsPositiveGridX()
    {
        var position = Polar.Position(bearingDegrees: 0, rangeNm: 1, frameOffsetDegrees: -90);

        Assert.That(position.x, Is.EqualTo(27.559496f));
    }

    [Test]
    public void PositionRoundTripPreservesRangeAndBearing(
        [Values(-88.2, 0.0, 315.9)] double offsetDegrees,
        [Values(0.0, 22.5, 90.0, 180.0, 270.0, 359.99, 360.0)] double bearingDegrees)
    {
        var (x, z) = Polar.Position(bearingDegrees, 2.75, offsetDegrees);
        double actualDegrees = Polar.BearingDegrees(x, z, offsetDegrees);

        // Compare the shortest angular difference so 360° and 0° represent the same north.
        double errorDegrees = Polar.Wrap(actualDegrees - bearingDegrees + 180) - 180;

        Assert.That(Polar.RangeNm(x, z), Is.EqualTo(2.75).Within(1e-5));
        Assert.That(errorDegrees, Is.EqualTo(0).Within(1e-5), "Bearing error in degrees");
    }
}
