using System;
using System.Linq;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Generators;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class CircleGeneratorTests
{
    [Test]
    public void DefaultsPlaceEightFollowersClockwiseFromZeroAtTwoNauticalMiles()
    {
        GeneratedLayout layout = CircleGenerator.Generate(8, CircleParameters.Default);

        Assert.That(layout.IsValid, Is.True);
        Assert.That(layout.Positions.Select(position => position.BearingDegrees),
            Is.EqualTo(new double[] { 0, 45, 90, 135, 180, 225, 270, 315 }));
        Assert.That(layout.Positions.Select(position => position.RangeNm), Is.All.EqualTo(2));
    }

    [TestCase(RotationDirection.Clockwise, 350, 50)]
    [TestCase(RotationDirection.Counterclockwise, 10, 310)]
    [TestCase(RotationDirection.Clockwise, -30, 30)]
    [TestCase(RotationDirection.Counterclockwise, 360, 300)]
    [TestCase(RotationDirection.Clockwise, -360, 60)]
    public void SixEligibleFollowersCrossNorthInListOrder(RotationDirection direction,
        double startDegrees, double secondDegrees)
    {
        var parameters = new CircleParameters(direction, 4, startDegrees);
        GeneratedLayout layout = CircleGenerator.Generate(6, parameters);

        Assert.That(layout.Positions, Has.Count.EqualTo(6));
        Assert.That(layout.Positions[0].BearingDegrees, Is.EqualTo(Polar.Wrap(startDegrees)));
        Assert.That(layout.Positions[1].BearingDegrees, Is.EqualTo(secondDegrees));
        Assert.That(layout.Positions.Select(position => position.RangeNm), Is.All.EqualTo(4));
    }

    [TestCase(1, RotationDirection.Clockwise)]
    [TestCase(1, RotationDirection.Counterclockwise)]
    [TestCase(2, RotationDirection.Clockwise)]
    [TestCase(2, RotationDirection.Counterclockwise)]
    public void SmallGroupsStartAtChosenBearing(int count, RotationDirection direction)
    {
        var parameters = new CircleParameters(direction, 200, 275.25);
        GeneratedLayout layout = CircleGenerator.Generate(count, parameters);

        Assert.That(layout.Positions, Has.Count.EqualTo(count));
        Assert.That(layout.Positions[0].BearingDegrees, Is.EqualTo(275.25));
        Assert.That(layout.Positions[0].RangeNm, Is.EqualTo(200));
        if (count == 2)
        {
            Assert.That(layout.Positions[1].BearingDegrees, Is.EqualTo(95.25));
        }
    }

    [TestCase(RotationDirection.Clockwise, 1)]
    [TestCase(RotationDirection.Counterclockwise, -1)]
    public void FractionalSeparationSurvivesBatchAssignment(RotationDirection direction, int sign)
    {
        const double radiusNm = 0.000123456789;
        var parameters = new CircleParameters(direction, radiusNm, 30.125);
        GeneratedLayout layout = CircleGenerator.Generate(7, parameters);
        var drafts = Enumerable.Range(0, 7).Select(_ => new CoordinateDraft(0, 55, 0)).ToArray();

        Assert.That(CoordinateDraft.TrySetTargets(drafts, layout.Positions), Is.True);
        for (int index = 0; index < drafts.Length; index++)
        {
            Assert.That(drafts[index].TryGetTarget(0, out _, out var coordinates), Is.True);
            double expected = Polar.Wrap(30.125 + sign * index * (360.0 / 7));
            Assert.That(coordinates.bearingDegrees, Is.EqualTo(expected).Within(1e-12));
            Assert.That(coordinates.rangeNm, Is.EqualTo(radiusNm));
        }
    }

    [TestCase(0, 2, 0)]
    [TestCase(-1, 2, 0)]
    [TestCase(3, 0, 0)]
    [TestCase(3, -1, 0)]
    [TestCase(3, 200.000001, 0)]
    [TestCase(3, double.NaN, 0)]
    [TestCase(3, double.PositiveInfinity, 0)]
    [TestCase(3, 2, double.NaN)]
    [TestCase(3, 2, double.NegativeInfinity)]
    [TestCase(3, 2, 360.001)]
    [TestCase(3, 2, -360.001)]
    public void InvalidInputProducesNoTargets(int count, double radiusNm, double startDegrees)
    {
        var parameters = new CircleParameters(RotationDirection.Clockwise, radiusNm, startDegrees);
        GeneratedLayout layout = CircleGenerator.Generate(count, parameters);

        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.Positions, Is.Empty);
        Assert.That(layout.ErrorMessage, Is.Not.Empty);
    }

    [Test]
    public void UnknownDirectionIsNotTreatedAsCounterclockwise()
    {
        var parameters = new CircleParameters((RotationDirection)99, 2, 0);
        Assert.That(CircleGenerator.Generate(3, parameters).IsValid, Is.False);
    }
}
