using System.Linq;
using ExtendedFormationEditor.Core.Generators;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class ArcGeneratorTests
{
    [Test]
    public void DefaultsSpanOneHundredAndTwentyDegreesClockwiseAcrossNorth()
    {
        AssertArc(ArcGenerator.Generate(5, ArcParameters.Default), 2, 300, 330, 0, 30, 60);
    }

    [TestCase(RotationDirection.Clockwise)]
    [TestCase(RotationDirection.Counterclockwise)]
    public void SingleFollowerUsesTheWrappedCentreInsteadOfEitherEndpoint(
        RotationDirection direction)
    {
        var parameters = new ArcParameters(direction, 200, -30.125, 80);

        AssertArc(ArcGenerator.Generate(1, parameters), 200, 329.875);
    }

    [Test]
    public void ReversingDirectionReversesTheSameEvenlySpacedStationsAcrossNorth()
    {
        var clockwise = new ArcParameters(RotationDirection.Clockwise, 4, 350, 90);
        var counterclockwise = new ArcParameters(RotationDirection.Counterclockwise, 4, 350, 90);

        AssertArc(ArcGenerator.Generate(4, clockwise), 4, 305, 335, 5, 35);
        AssertArc(ArcGenerator.Generate(4, counterclockwise), 4, 35, 5, 335, 305);
    }

    [TestCase(-360)]
    [TestCase(360)]
    public void TwoFollowersUseBothEndpointsEvenForAnAlmostFullCircle(double centreDegrees)
    {
        var parameters = new ArcParameters(RotationDirection.Clockwise, 2, centreDegrees, 359.999);

        AssertArc(ArcGenerator.Generate(2, parameters), 2, 180.0005, 179.9995);
    }

    [Test]
    public void NarrowArcPreservesFractionalIntervalsAndRadius()
    {
        const double radiusNm = 0.000123456789;
        var parameters = new ArcParameters(RotationDirection.Clockwise, radiusNm, 30.125, 0.001);

        AssertArc(ArcGenerator.Generate(4, parameters), radiusNm,
            30.1245, 30.124833333333333, 30.125166666666667, 30.1255);
    }

    [TestCase(0, 2)]
    [TestCase(-1, 2)]
    [TestCase(3, 0)]
    [TestCase(3, -1)]
    [TestCase(3, 200.000001)]
    [TestCase(3, double.NaN)]
    [TestCase(3, double.PositiveInfinity)]
    [TestCase(3, double.NegativeInfinity)]
    public void InvalidCountOrRadiusProducesNoTargets(int count, double radiusNm)
    {
        var parameters = new ArcParameters(RotationDirection.Clockwise, radiusNm, 0, 120);

        AssertRejected(ArcGenerator.Generate(count, parameters));
    }

    [TestCase(-360.001)]
    [TestCase(360.001)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void InvalidCentreIsRejectedRatherThanWrapped(double centreDegrees)
    {
        var parameters = new ArcParameters(RotationDirection.Clockwise, 2, centreDegrees, 120);

        AssertRejected(ArcGenerator.Generate(3, parameters));
    }

    [TestCase(-0.001)]
    [TestCase(0)]
    [TestCase(360)]
    [TestCase(360.001)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void InvalidWidthIsRejectedEvenForASingleFollower(double widthDegrees)
    {
        var parameters = new ArcParameters(RotationDirection.Clockwise, 2, 0, widthDegrees);

        AssertRejected(ArcGenerator.Generate(1, parameters));
        AssertRejected(ArcGenerator.Generate(3, parameters));
    }

    [Test]
    public void UnknownDirectionProducesNoTargets()
    {
        var parameters = new ArcParameters((RotationDirection)99, 2, 0, 120);

        AssertRejected(ArcGenerator.Generate(3, parameters));
    }

    private static void AssertArc(GeneratedLayout layout, double radiusNm,
        params double[] expectedBearingsDegrees)
    {
        Assert.That(layout.IsValid, Is.True);
        Assert.That(layout.Positions.Select(position => position.BearingDegrees),
            Is.EqualTo(expectedBearingsDegrees).Within(1e-12));
        Assert.That(layout.Positions.Select(position => position.RangeNm),
            Is.All.EqualTo(radiusNm));
    }

    private static void AssertRejected(GeneratedLayout layout)
    {
        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.Positions, Is.Empty);
        Assert.That(layout.ErrorMessage, Is.Not.Empty);
    }
}
