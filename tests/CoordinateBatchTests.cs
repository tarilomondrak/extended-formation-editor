using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Generators;
using ExtendedFormationEditor.Core.Plot;
using NUnit.Framework;
using static ExtendedFormationEditor.Core.BearingReference;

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
        Assert.That(grid.RangeText, Is.EqualTo("0.00"));
        Assert.That(grid.TryGetTarget(30, out _, out var gridCoordinates), Is.True);
        Assert.That(gridCoordinates, Is.EqualTo((0.125, 0.001)));
        Assert.That(bow.BearingText, Is.EqualTo("-090"));
        Assert.That(bow.TryGetTarget(0, out _, out var bowCoordinates), Is.True);
        Assert.That(bowCoordinates, Is.EqualTo((269.75, 200.0)));
    }

    [Test]
    public void ManualRangeEditPreservesGeneratedBearingsAndOtherFollowersUntilRegeneration()
    {
        var drafts = new[] { new CoordinateDraft(0, 55, 0), new CoordinateDraft(55, 0, 0) };
        var parameters = new CircleParameters(RotationDirection.Clockwise, 3.125, 12.375);
        GeneratedLayout layout = CircleGenerator.Generate(drafts.Length, parameters);
        Assert.That(CoordinateDraft.TrySetTargets(drafts, layout.Positions), Is.True);

        drafts[0].RangeText = "4.25";

        Assert.That(drafts[0].TryGetTarget(0, out _, out var edited), Is.True);
        Assert.That(edited, Is.EqualTo((12.375, 4.25)));
        Assert.That(drafts[1].TryGetTarget(0, out _, out var untouched), Is.True);
        Assert.That(untouched, Is.EqualTo((192.375, 3.125)));

        GeneratedLayout regenerated = CircleGenerator.Generate(drafts.Length, parameters);
        Assert.That(CoordinateDraft.TrySetTargets(drafts, regenerated.Positions), Is.True);
        Assert.That(drafts[0].TryGetTarget(0, out _, out var restored), Is.True);
        Assert.That(restored, Is.EqualTo((12.375, 3.125)));
    }

    [TestCase(GridNorth, GridNorth, 0, 0)]
    [TestCase(RelativeToBow, GridNorth, 0, 0)]
    [TestCase(GridNorth, RelativeToBow, 350, 10)]
    [TestCase(RelativeToBow, RelativeToBow, 350, 10)]
    public void GeneratedStationFollowsSelectedReferenceAcrossNorth(
        BearingReference stored, BearingReference selected,
        double initialGridDegrees, double finalGridDegrees)
    {
        double offsetDegrees = Polar.FrameOffsetDegrees(stored, selected, 350);
        var draft = new CoordinateDraft(55, 0, offsetDegrees, selected);
        var preview = new StationPreview(draft, stored, selected, 350);
        GeneratedLayout layout = CircleGenerator.Generate(1, CircleParameters.Default);
        Assert.That(CoordinateDraft.TrySetTargets(new[] { draft }, layout.Positions), Is.True);

        preview.Refresh(350);
        AssertGeneratedPosition(preview, 350, initialGridDegrees);

        offsetDegrees = Polar.FrameOffsetDegrees(stored, selected, 10);
        draft.FollowHeading(offsetDegrees);
        preview.Refresh(10);
        AssertGeneratedPosition(preview, 10, finalGridDegrees);
        Assert.That(draft.TryGetTarget(offsetDegrees, out var target), Is.True);
        Assert.That(target, Is.EqualTo(preview.Position));
    }

    private static void AssertGeneratedPosition(StationPreview preview, double headingDegrees,
        double expectedGridDegrees)
    {
        // The default Circle starts 2 NM along +Z in the selected frame. Only the plot
        // rotates that vector to grid north, at 50 pixels per NM on this 5 NM plot.
        Assert.That(preview.Coordinates, Is.EqualTo((0.0, 2.0)));
        Assert.That(preview.Position.x, Is.Zero);
        Assert.That(preview.Position.z, Is.EqualTo(55.118992).Within(1e-5));

        var projection = new PlotProjection(PlotScale.AtLeast(5), 250);
        var actual = projection.StationOffset(preview.Position.x, preview.Position.z,
            preview.Reference, headingDegrees);
        var expected = PlotProjection.BearingOffset(expectedGridDegrees, 100);

        Assert.That(actual.rightPixels, Is.EqualTo(expected.rightPixels).Within(1e-5));
        Assert.That(actual.downPixels, Is.EqualTo(expected.downPixels).Within(1e-5));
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
