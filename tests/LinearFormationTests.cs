using System.Linq;
using ExtendedFormationEditor.Core.Generators;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class LinearFormationTests
{
    [Test]
    public void DefaultsPlaceFollowersInListOrderAtTwoNauticalMileIntervals()
    {
        AssertStations(LineAheadGenerator.Generate(3, LineAheadParameters.Default),
            (180, 2), (180, 4), (180, 6));
        AssertStations(LineAbreastGenerator.Generate(5, LineAbreastParameters.Default),
            (90, 2), (270, 2), (90, 4), (270, 4), (90, 6));
        AssertStations(EchelonGenerator.Generate(3, EchelonParameters.Default),
            (225, 2), (225, 4), (225, 6));
    }

    [Test]
    public void LastLeaderPlacesFollowersDirectlyAhead()
    {
        var parameters = new LineAheadParameters(LeaderPlacement.Last, 1.25);

        AssertStations(LineAheadGenerator.Generate(2, parameters), (0, 1.25), (0, 2.5));
    }

    [Test]
    public void CentrePairsFollowersAndPlacesAnyExtraOnTheChosenSide()
    {
        var parameters = new LineAbreastParameters(LineAbreastLeader.Centre, FormationSide.Port, 3);

        AssertStations(LineAbreastGenerator.Generate(1, parameters), (270, 3));
        AssertStations(LineAbreastGenerator.Generate(3, parameters), (270, 3), (90, 3), (270, 6));
        AssertStations(LineAbreastGenerator.Generate(4, parameters),
            (270, 3), (90, 3), (270, 6), (90, 6));
    }

    [TestCase(LineAbreastLeader.PortEnd, FormationSide.Port, 90)]
    [TestCase(LineAbreastLeader.StarboardEnd, FormationSide.Starboard, 270)]
    public void EndLeaderDeterminesDirectionRegardlessOfFirstSide(LineAbreastLeader leader,
        FormationSide firstSide, double bearingDegrees)
    {
        var parameters = new LineAbreastParameters(leader, firstSide, 1.5);

        AssertStations(LineAbreastGenerator.Generate(2, parameters),
            (bearingDegrees, 1.5), (bearingDegrees, 3));
    }

    [TestCase(FormationSide.Port, 0, 270)]
    [TestCase(FormationSide.Starboard, 0, 90)]
    [TestCase(FormationSide.Port, 17.625, 252.375)]
    [TestCase(FormationSide.Starboard, 63.25, 153.25)]
    [TestCase(FormationSide.Port, 90, 180)]
    [TestCase(FormationSide.Starboard, 90, 180)]
    public void EchelonMeasuresAngleAftFromTheBeam(FormationSide side, double angleDegrees,
        double bearingDegrees)
    {
        var parameters = new EchelonParameters(side, 1.25, angleDegrees);

        AssertStations(EchelonGenerator.Generate(2, parameters),
            (bearingDegrees, 1.25), (bearingDegrees, 2.5));
    }

    [Test]
    public void LastStationMayReachTwoHundredNauticalMilesButNotExceedIt()
    {
        var ahead = new LineAheadParameters(LeaderPlacement.First, 100);
        var end = new LineAbreastParameters(LineAbreastLeader.PortEnd, FormationSide.Port, 100);
        var centre = new LineAbreastParameters(LineAbreastLeader.Centre, FormationSide.Port, 100);
        var echelon = new EchelonParameters(FormationSide.Starboard, 100, 30);

        AssertStations(LineAheadGenerator.Generate(2, ahead), (180, 100), (180, 200));
        AssertStations(LineAbreastGenerator.Generate(2, end), (90, 100), (90, 200));
        AssertStations(LineAbreastGenerator.Generate(4, centre),
            (270, 100), (90, 100), (270, 200), (90, 200));
        AssertStations(EchelonGenerator.Generate(2, echelon), (120, 100), (120, 200));

        AssertRejected(LineAheadGenerator.Generate(3, ahead));
        AssertRejected(LineAbreastGenerator.Generate(3, end));
        AssertRejected(LineAbreastGenerator.Generate(5, centre));
        AssertRejected(EchelonGenerator.Generate(3, echelon));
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
        AssertRejected(LineAheadGenerator.Generate(count,
            new LineAheadParameters(LeaderPlacement.First, spacingNm)));
        AssertRejected(LineAbreastGenerator.Generate(count,
            new LineAbreastParameters(LineAbreastLeader.Centre, FormationSide.Port, spacingNm)));
        AssertRejected(EchelonGenerator.Generate(count,
            new EchelonParameters(FormationSide.Port, spacingNm, 45)));
    }

    [TestCase(-0.001)]
    [TestCase(90.001)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void InvalidEchelonAngleProducesNoTargets(double angleDegrees)
    {
        var parameters = new EchelonParameters(FormationSide.Port, 2, angleDegrees);

        AssertRejected(EchelonGenerator.Generate(3, parameters));
    }

    [Test]
    public void MissingDropdownSelectionsCannotSilentlyChooseADirection()
    {
        var ahead = new LineAheadParameters((LeaderPlacement)(-1), 2);
        var abreast = new LineAbreastParameters((LineAbreastLeader)(-1), FormationSide.Port, 2);
        var centre = new LineAbreastParameters(LineAbreastLeader.Centre, (FormationSide)(-1), 2);
        var echelon = new EchelonParameters((FormationSide)(-1), 2, 45);

        AssertRejected(LineAheadGenerator.Generate(1, ahead));
        AssertRejected(LineAbreastGenerator.Generate(1, abreast));
        AssertRejected(LineAbreastGenerator.Generate(1, centre));
        AssertRejected(EchelonGenerator.Generate(1, echelon));
    }

    private static void AssertStations(GeneratedLayout layout,
        params (double BearingDegrees, double RangeNm)[] expected)
    {
        Assert.That(layout.IsValid, Is.True);
        var coordinates = layout.Positions.Select(position =>
            (position.BearingDegrees, position.RangeNm));

        Assert.That(coordinates, Is.EqualTo(expected));
    }

    private static void AssertRejected(GeneratedLayout layout)
    {
        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.Positions, Is.Empty);
        Assert.That(layout.ErrorMessage, Is.Not.Empty);
    }
}
