using System;
using ExtendedFormationEditor.Core;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class CoordinateBatchTests
{
    [TestCase(double.NaN, 1)]
    [TestCase(double.PositiveInfinity, 1)]
    [TestCase(double.NegativeInfinity, 1)]
    [TestCase(90, double.NaN)]
    [TestCase(90, double.PositiveInfinity)]
    [TestCase(90, double.NegativeInfinity)]
    [TestCase(90, -1)]
    [TestCase(90, 0)]
    [TestCase(90, 200.000001)]
    public void InvalidLastTargetPreservesPrecisionAndIncompleteInput(
        double bearingDegrees, double rangeNm)
    {
        var precise = new CoordinateDraft(0, 55, 0);
        Assert.That(precise.TrySetTarget(51.375, 4.028), Is.True);
        var incomplete = new CoordinateDraft(0, 55, 0) { BearingText = "-", RangeText = "" };
        var untouched = new CoordinateDraft(0, 55, 0);
        var drafts = new[] { precise, incomplete, untouched };
        var positions = new[]
        {
            new FormationPosition(51.25, 4.01),
            new FormationPosition(90, 2),
            new FormationPosition(bearingDegrees, rangeNm)
        };

        Assert.That(CoordinateDraft.TrySetTargets(drafts, positions), Is.False);

        Assert.That(precise.TryGetTarget(0, out _, out var coordinates), Is.True);
        Assert.That(coordinates, Is.EqualTo((51.375, 4.028)));
        Assert.That(incomplete.BearingText, Is.EqualTo("-"));
        Assert.That(incomplete.RangeText, Is.Empty);
        Assert.That(incomplete.TryGetTarget(0, out _), Is.False);
        Assert.That(untouched.HasChanges, Is.False);
    }

    [Test]
    public void ValidBatchKeepsOrderedPreciseTargetsAtRangeAndBearingBoundaries()
    {
        var grid = new CoordinateDraft(0, 55, 0) { BearingText = "-" };
        var bow = new CoordinateDraft(0, 55, 0, BearingReference.RelativeToBow);
        var positions = new[]
        {
            new FormationPosition(360.125, 0.001),
            new FormationPosition(-90.25, 200)
        };

        Assert.That(CoordinateDraft.TrySetTargets(new[] { grid, bow }, positions), Is.True);

        grid.FollowHeading(30);
        Assert.That(grid.BearingText, Is.EqualTo("000"));
        Assert.That(grid.RangeText, Is.EqualTo("0.0"));
        Assert.That(grid.TryGetTarget(30, out _, out var gridCoordinates), Is.True);
        Assert.That(gridCoordinates, Is.EqualTo((0.125, 0.001)));
        Assert.That(bow.BearingText, Is.EqualTo("-090"));
        Assert.That(bow.TryGetTarget(0, out _, out var bowCoordinates), Is.True);
        Assert.That(bowCoordinates, Is.EqualTo((269.75, 200.0)));
    }

    [Test]
    public void EmptyBatchIsRejected()
    {
        Assert.That(CoordinateDraft.TrySetTargets(
            Array.Empty<CoordinateDraft>(), Array.Empty<FormationPosition>()), Is.False);
    }

    [TestCase(1, 2)]
    [TestCase(2, 1)]
    public void CountMismatchLeavesDraftsUnchanged(int draftCount, int positionCount)
    {
        var drafts = new[] { new CoordinateDraft(0, 55, 0), new CoordinateDraft(55, 0, 0) };
        var positions = new[] { new FormationPosition(45, 3), new FormationPosition(135, 4) };

        Assert.That(CoordinateDraft.TrySetTargets(
            drafts[..draftCount], positions[..positionCount]), Is.False);

        Assert.That(drafts[0].HasChanges, Is.False);
        Assert.That(drafts[1].HasChanges, Is.False);
    }
}
