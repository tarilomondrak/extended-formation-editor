using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Generators;
using NUnit.Framework;

namespace ExtendedFormationEditor.Tests;

internal sealed class GeneratedLayoutTests
{
    [Test]
    public void LayoutKeepsPreciseTargetsInOrderIndependentlyOfGeneratorBuffer()
    {
        var positions = new[]
        {
            new FormationPosition(-0.125, 0.000123456789),
            new FormationPosition(720, 200)
        };

        GeneratedLayout layout = GeneratedLayout.Create(positions);
        positions[0] = default;

        Assert.That(layout.IsValid, Is.True);
        Assert.That(layout.ErrorMessage, Is.Null);
        Assert.That(layout.Positions[0].BearingDegrees, Is.EqualTo(359.875));
        Assert.That(layout.Positions[0].RangeNm, Is.EqualTo(0.000123456789));
        Assert.That(layout.Positions[1].BearingDegrees, Is.Zero);
        Assert.That(layout.Positions[1].RangeNm, Is.EqualTo(200));
    }

    [TestCase(double.NaN, 1)]
    [TestCase(double.PositiveInfinity, 1)]
    [TestCase(90, double.NaN)]
    [TestCase(90, double.NegativeInfinity)]
    [TestCase(90, 0)]
    [TestCase(90, 200.000001)]
    public void InvalidFollowerRejectsEntireProposal(double bearingDegrees, double rangeNm)
    {
        GeneratedLayout layout = GeneratedLayout.Create(new[]
        {
            new FormationPosition(0, 4),
            new FormationPosition(bearingDegrees, rangeNm)
        });

        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.ErrorMessage, Does.Contain("follower 2"));
        Assert.That(layout.Positions, Is.Empty);
    }

    [Test]
    public void RejectedProposalPreservesExistingManualDraft()
    {
        var draft = new CoordinateDraft(0, 55, 0);
        Assert.That(draft.TrySetTarget(35.125, 6.001), Is.True);
        GeneratedLayout layout = GeneratedLayout.Failure("Invalid spacing.");

        Assert.That(CoordinateDraft.TrySetTargets(new[] { draft }, layout.Positions), Is.False);
        Assert.That(draft.TryGetTarget(0, out _, out var coordinates), Is.True);
        Assert.That(coordinates, Is.EqualTo((35.125, 6.001)));
    }

    [Test]
    public void EmptyProposalCannotSucceed()
    {
        GeneratedLayout layout = GeneratedLayout.Create(System.Array.Empty<FormationPosition>());

        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.ErrorMessage, Is.Not.Empty);
    }

    [Test]
    public void ParameterFailurePreservesExplanationWithoutProvidingTargets()
    {
        GeneratedLayout layout = GeneratedLayout.Failure("Enter a positive radius.");

        Assert.That(layout.IsValid, Is.False);
        Assert.That(layout.ErrorMessage, Is.EqualTo("Enter a positive radius."));
        Assert.That(layout.Positions, Is.Empty);
    }
}
