using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using NUnit.Framework;
using static ExtendedFormationEditor.Core.BearingReference;

namespace ExtendedFormationEditor.Tests;

internal sealed class BowLayoutEditsTests
{
    private EditableStation first;
    private EditableStation second;
    private BowLayoutEdits edits;

    [SetUp]
    public void SetUp()
    {
        var leader = new EditableStation("Leader", "L", null, true, (0, 0),
            RelativeToBow, RelativeToBow, 275);
        first = Follower("First");
        second = Follower("Second");
        edits = new BowLayoutEdits(new[] { leader, first, second });
    }

    private static EditableStation Follower(string name)
    {
        var station = new EditableStation(name, name, null, false,
            Polar.FromNauticalMiles(0, 2), RelativeToBow, RelativeToBow, 275);
        station.SetEditable(true);

        return station;
    }

    [Test]
    public void TypingAndReturningToTheOriginalPositionNeverSubmit()
    {
        first.UpdateText("1", "2.0");
        first.UpdateText("12", "2.0");
        edits.Submit(_ => Assert.Fail("Typing must not submit."));
        first.UpdateText("000", "2.0");
        Assert.That(edits.Complete(), Is.Null);
        Assert.That(edits.HasPending, Is.False);
    }

    [TestCase("360")]
    [TestCase("-360")]
    public void EquivalentBowBearingsDoNotSubmit(string bearing)
    {
        first.UpdateText(bearing, "2.0");
        Assert.That(edits.Complete(), Is.Null);
        Assert.That(edits.HasPending, Is.False);
    }

    [Test]
    public void RepeatingTheSameLayoutIsIgnoredButSubDisplayChangesAreKept()
    {
        first.TrySetTarget(30.125, 3.125);
        edits.Complete();
        edits.Submit(_ => { });
        first.TrySetTarget(30.125, 3.125);
        edits.Complete();
        Assert.That(edits.HasPending, Is.False);
        first.TrySetTarget(30.126, 3.125);
        edits.Complete();
        Assert.That(edits.HasPending, Is.True);
    }

    [Test]
    public void OneBatchExcludesLeaderAndIgnoresDuplicateAndReentrantCompletion()
    {
        first.TrySetTarget(359.75, 4.027);
        second.TrySetTarget(-90, 2);
        edits.Complete();
        edits.Complete();
        int calls = 0;
        edits.Submit(changes =>
        {
            calls++;
            Assert.That(changes.Count, Is.EqualTo(2));
            Assert.That(changes[0].Index, Is.EqualTo(1));
            Assert.That(changes[1].Index, Is.EqualTo(2));
            edits.Complete();
            edits.Submit(_ => Assert.Fail("Nested submission."));
        });

        edits.Complete();
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(edits.HasPending, Is.False);
        Assert.That(first.HasChanges, Is.False);
        Assert.That(second.HasChanges, Is.False);
    }

    [Test]
    public void InvalidFollowerRejectsTheEntireLayoutIncludingEarlierPendingTargets()
    {
        first.TrySetTarget(60, 3);
        edits.Complete();
        second.UpdateText("-", "3");
        Assert.That(edits.Complete(), Does.Contain("Second"));
        Assert.That(edits.HasPending, Is.False);
        second.UpdateText("090", "3");
        Assert.That(edits.Complete(), Is.Null);
        Assert.That(edits.HasPending, Is.True);
    }

    [Test]
    public void CancellationDropsPendingWorkWithoutAdvancingTheBaseline()
    {
        first.TrySetTarget(60, 3);
        edits.Complete();
        edits.Cancel();
        edits.Submit(_ => Assert.Fail("Cancelled submission."));
        Assert.That(first.HasChanges, Is.True);
        edits.Complete();
        Assert.That(edits.HasPending, Is.True);
    }

    [Test]
    public void LaterKeystrokesCannotEnterTheCompletedBatchOrBeOverwritten()
    {
        first.UpdateText("120", "2.0");
        var expected = first.Preview.Position;
        edits.Complete();
        first.UpdateText("130", "2.0");
        edits.Submit(changes => Assert.That(changes[0].Position, Is.EqualTo(expected)));
        Assert.That(first.Coordinates.BearingText, Is.EqualTo("130"));
        edits.Complete();
        Assert.That(edits.HasPending, Is.True);
    }

    [Test]
    public void SubsequentEditsKeepUndisplayedPrecisionAndCanRestoreTheOpeningLayout()
    {
        first.TrySetTarget(359.75, 4.027);
        edits.Complete();
        edits.Submit(_ => { });
        first.UpdateText("090", first.Coordinates.RangeText);
        Assert.That(first.Preview.Coordinates.rangeNm, Is.EqualTo(4.027));
        first.UpdateText("000", "2.0");
        edits.Complete();
        Assert.That(edits.HasPending, Is.True);
    }

    [Test]
    public void ExactRangeLimitReachesTheNativeBoundaryWithoutRoundingUp()
    {
        first.UpdateText("090", "200");
        edits.Complete();
        Assert.That(edits.HasPending, Is.True);
        edits.Submit(changes => Assert.That(changes[0].OffsetNm.starboardNm, Is.EqualTo(200f)));
    }

    [Test]
    public void AHeadingChangeDoesNotRotateOrResubmitAnAcceptedBowTarget()
    {
        first.TrySetTarget(359.75, 4.027);
        edits.Complete();
        edits.Submit(_ => { });
        first.FollowHeading(RelativeToBow, 1, editingBearing: false);
        edits.Complete();
        Assert.That(edits.HasPending, Is.False);
        first.UpdateText(first.Coordinates.BearingText, "5");
        Assert.That(first.Preview.Coordinates.bearingDegrees, Is.EqualTo(359.75));
    }

    [Test]
    public void FailedNotificationIsNotRetriedOrAcknowledged()
    {
        first.TrySetTarget(60, 3);
        edits.Complete();
        Assert.Throws<InvalidOperationException>(() =>
            edits.Submit(_ => throw new InvalidOperationException()));
        Assert.That(edits.HasPending, Is.False);
        Assert.That(first.HasChanges, Is.True);
    }
}
