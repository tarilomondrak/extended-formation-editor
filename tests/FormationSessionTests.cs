using System.Collections.Generic;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Generators;
using NUnit.Framework;
using static ExtendedFormationEditor.Core.BearingReference;

namespace ExtendedFormationEditor.Tests;

internal sealed class FormationSessionTests
{
    private static EditableStation Station(string name, bool leader = false)
    {
        var station = new EditableStation(name, name, null, leader, Polar.Position(0, 1, 0),
            GridNorth, GridNorth, 0);
        station.SetEditable(!leader);

        return station;
    }

    private static GeneratedLayout TwoTargets() => GeneratedLayout.Create(new[]
    {
        new FormationPosition(20.25, 2.125),
        new FormationPosition(310.75, 4.875)
    });

    [Test]
    public void AssignmentKeepsHostOrderAndSkipsLeaderAndLockedDrafts()
    {
        var leader = Station("Leader", leader: true);
        var first = Station("Zulu");
        var locked = Station("Bravo");
        var last = Station("Alpha");
        locked.UpdateText("-", "3");
        locked.SetEditable(false);
        var stations = new[] { leader, first, locked, last };
        var session = new FormationSession(stations, GridNorth, 0);

        bool assigned = session.TrySetLayout(new[] { first, last }, TwoTargets(), out string error);

        Assert.That(assigned, Is.True, error);
        Assert.That(session.Stations, Is.EqualTo(stations));
        Assert.That(leader.HasChanges, Is.False);
        Assert.That(first.Preview.Coordinates, Is.EqualTo((20.25, 2.125)));
        Assert.That(locked.Coordinates.BearingText, Is.EqualTo("-"));
        Assert.That(locked.Coordinates.RangeText, Is.EqualTo("3"));
        Assert.That(last.Preview.Coordinates, Is.EqualTo((310.75, 4.875)));
    }

    [Test]
    public void LockChangesAvailabilityWithoutHidingPendingChanges()
    {
        var follower = Station("Follower");
        var session = new FormationSession(new[] { follower }, GridNorth, 0);
        Assert.That(session.HasStationChanges, Is.False);
        Assert.That(session.HasEditableFollowers, Is.True);

        follower.TrySetTarget(90, 2);
        follower.SetEditable(false);
        Assert.That(session.HasEditableFollowers, Is.False);
        Assert.That(session.HasStationChanges, Is.True);

        follower.SetEditable(true);
        Assert.That(session.HasEditableFollowers, Is.True);
        Assert.That(session.HasStationChanges, Is.True);
    }

    [Test]
    public void LockingAnOlderPreviewRejectsLateEditsWithoutChangingTheNewPreview()
    {
        var older = BowPreview();
        var current = BowPreview();
        var participants = new[] { older.Stations[1], older.Stations[2] };
        participants[0].TrySetTarget(90, 2);
        foreach (var station in older.Stations)
        {
            station.SetEditable(false);
        }

        Assert.That(older.TrySetLayout(participants, TwoTargets(), out _), Is.False);
        Assert.That(participants[0].TrySetTarget(45, 4), Is.False);
        Assert.That(current.HasStationChanges, Is.False);
        Assert.That(current.Stations[1].TrySetTarget(180, 3), Is.True);
        Assert.That(participants[0].Preview.Coordinates, Is.EqualTo((90d, 2d)));
        Assert.That(current.Stations[1].Preview.Coordinates, Is.EqualTo((180d, 3d)));
    }

    private static FormationSession BowPreview()
    {
        var stations = new List<EditableStation>();
        foreach (string name in new[] { "Leader", "First", "Second" })
        {
            var station = new EditableStation(name, name, null, name == "Leader",
                Polar.FromNauticalMiles(0, 1), RelativeToBow, RelativeToBow, 275);
            station.SetEditable(true);
            stations.Add(station);
        }

        return new FormationSession(stations, RelativeToBow, 275);
    }

    [Test]
    public void ChangedParticipantsRejectLayoutEvenWhenCountIsUnchanged()
    {
        var first = Station("First");
        var second = Station("Second");
        var third = Station("Third");
        third.SetEditable(false);
        var session = new FormationSession(new[] { first, second, third }, GridNorth, 0);
        var participants = new[] { first, second };
        second.SetEditable(false);
        third.SetEditable(true);

        Assert.That(session.TrySetLayout(participants, TwoTargets(), out _), Is.False);
        Assert.That(session.HasStationChanges, Is.False);
    }

    [Test]
    public void ReversedParticipantsCannotSwapAssignments()
    {
        var first = Station("Escort");
        var second = Station("Escort");
        var session = new FormationSession(new[] { first, second }, GridNorth, 0);

        Assert.That(session.TrySetLayout(new[] { second, first }, TwoTargets(), out _), Is.False);
        Assert.That(session.HasStationChanges, Is.False);
    }

    [Test]
    public void RejectedAndMismatchedLayoutsPreserveDraftsWithoutNotifications()
    {
        var follower = Station("Follower");
        var participants = new[] { follower };
        var session = new FormationSession(participants, GridNorth, 0);
        follower.TrySetTarget(67.125, 3.75);
        follower.FieldsChanged += () => Assert.Fail("Unexpected field refresh.");
        session.LayoutChanged += () => Assert.Fail("Unexpected layout refresh.");

        var rejected = GeneratedLayout.Failure("Invalid spacing.");
        Assert.That(session.TrySetLayout(participants, rejected, out string error), Is.False);
        Assert.That(error, Is.EqualTo(rejected.ErrorMessage));
        Assert.That(session.TrySetLayout(participants, TwoTargets(), out error), Is.False);
        Assert.That(error, Is.Not.Empty);
        Assert.That(follower.Coordinates.TryGetTarget(0, out _, out var coordinates), Is.True);
        Assert.That(coordinates, Is.EqualTo((67.125, 3.75)));
    }

    [Test]
    public void EveryPreviewIsCurrentBeforeRowsAndOnePlotNotification()
    {
        var first = Station("First");
        var second = Station("Second");
        var followers = new[] { first, second };
        var session = new FormationSession(followers, GridNorth, 0);
        var notifications = new List<string>();
        first.FieldsChanged += () =>
        {
            Assert.That(first.Preview.Coordinates, Is.EqualTo((20.25, 2.125)));
            Assert.That(second.Preview.Coordinates, Is.EqualTo((310.75, 4.875)));
            notifications.Add("first");
        };
        second.FieldsChanged += () => notifications.Add("second");
        session.LayoutChanged += () => notifications.Add("plot");

        Assert.That(session.TrySetLayout(followers, TwoTargets(), out _), Is.True);
        Assert.That(notifications, Is.EqualTo(new[] { "first", "second", "plot" }));
    }
}
