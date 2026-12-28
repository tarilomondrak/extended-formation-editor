using System.Linq;
using ExtendedFormationEditor.Core.Generators;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class VicGeneratorTests
{
    [Test]
    public void DefaultsAlternateAftFromStarboardAtTwoNauticalMileIntervals()
    {
        AssertStations(VicGenerator.Generate(5, VicParameters.Default),
            (135, 2), (225, 2), (135, 4), (225, 4), (135, 6));
    }

    [TestCase(LeaderPlacement.First, FormationSide.Starboard, 120, 240)]
    [TestCase(LeaderPlacement.First, FormationSide.Port, 240, 120)]
    [TestCase(LeaderPlacement.Last, FormationSide.Starboard, 60, 300)]
    [TestCase(LeaderPlacement.Last, FormationSide.Port, 300, 60)]
    public void ChosenSideGetsTheFirstFollowerAndAnyUnpairedFollower(LeaderPlacement leader,
        FormationSide firstSide, double firstBearingDegrees, double secondBearingDegrees)
    {
        var parameters = new VicParameters(leader, firstSide, 1.25, 30);

        AssertStations(VicGenerator.Generate(1, parameters), (firstBearingDegrees, 1.25));
        AssertStations(VicGenerator.Generate(3, parameters),
            (firstBearingDegrees, 1.25), (secondBearingDegrees, 1.25), (firstBearingDegrees, 2.5));
    }

    [TestCase(LeaderPlacement.First)]
    [TestCase(LeaderPlacement.Last)]
    public void ZeroAnglePlacesBothWingsOnTheBeam(LeaderPlacement leader)
    {
        var parameters = new VicParameters(leader, FormationSide.Starboard, 2, 0);

        AssertStations(VicGenerator.Generate(2, parameters), (90, 2), (270, 2));
    }

    [Test]
    public void NarrowWingsRetainFractionalBearingsAndSpacingOnBothSidesOfNorth()
    {
        const double spacingNm = 0.000123456789;
        var parameters = new VicParameters(LeaderPlacement.Last, FormationSide.Port,
            spacingNm, 89.999999);

        AssertStations(VicGenerator.Generate(4, parameters),
            (359.999999, spacingNm), (0.000001, spacingNm),
            (359.999999, 2 * spacingNm), (0.000001, 2 * spacingNm));
    }

    [Test]
    public void EachWingMayReachTwoHundredNauticalMilesButNotExceedIt()
    {
        var parameters = new VicParameters(LeaderPlacement.First, FormationSide.Port, 100, 45);

        AssertStations(VicGenerator.Generate(4, parameters),
            (225, 100), (135, 100), (225, 200), (135, 200));
        AssertRejected(VicGenerator.Generate(5, parameters));
    }

    [TestCase(0, 2)]
    [TestCase(-1, 2)]
    [TestCase(1, 0)]
    [TestCase(1, -1)]
    [TestCase(1, 200.000001)]
    [TestCase(1, double.NaN)]
    [TestCase(1, double.PositiveInfinity)]
    [TestCase(1, double.NegativeInfinity)]
    public void InvalidCountOrSpacingProducesNoTargets(int count, double spacingNm)
    {
        var parameters = new VicParameters(
            LeaderPlacement.First, FormationSide.Port, spacingNm, 45);

        AssertRejected(VicGenerator.Generate(count, parameters));
    }

    [TestCase(-0.001)]
    [TestCase(90)]
    [TestCase(90.001)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void InvalidAngleProducesNoTargets(double angleDegrees)
    {
        var parameters = new VicParameters(
            LeaderPlacement.Last, FormationSide.Port, 2, angleDegrees);

        AssertRejected(VicGenerator.Generate(3, parameters));
    }

    [Test]
    public void UnknownLeaderOrSideProducesNoTargets()
    {
        var unknownLeader = new VicParameters((LeaderPlacement)(-1), FormationSide.Port, 2, 45);
        var unknownSide = new VicParameters(LeaderPlacement.First, (FormationSide)(-1), 2, 45);

        AssertRejected(VicGenerator.Generate(1, unknownLeader));
        AssertRejected(VicGenerator.Generate(1, unknownSide));
    }

    private static void AssertStations(GeneratedLayout layout,
        params (double BearingDegrees, double RangeNm)[] expected)
    {
        Assert.That(layout.IsValid, Is.True);
        Assert.That(layout.Positions.Select(position => position.BearingDegrees),
            Is.EqualTo(expected.Select(station => station.BearingDegrees)).Within(1e-12));
        Assert.That(layout.Positions.Select(position => position.RangeNm),
            Is.EqualTo(expected.Select(station => station.RangeNm)));
    }

    private static void AssertRejected(GeneratedLayout layout)
    {
        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.Positions, Is.Empty);
        Assert.That(layout.ErrorMessage, Is.Not.Empty);
    }
}
