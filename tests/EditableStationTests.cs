using System.Collections.Generic;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using NUnit.Framework;
using static ExtendedFormationEditor.Core.BearingReference;

namespace ExtendedFormationEditor.Tests;

internal sealed class EditableStationTests
{
    private static EditableStation CreateStation(bool leader = false,
        BearingReference stored = GridNorth, float headingDegrees = 0)
    {
        var station = new EditableStation("Cardiff D108", "Cardiff", "Type 42", leader,
            Polar.Position(0, 2, 0), stored, GridNorth, headingDegrees);
        station.SetEditable(true);

        return station;
    }

    [Test]
    public void LeaderCannotBeUnlocked()
    {
        var leader = CreateStation(leader: true);

        Assert.That(leader.IsEditable, Is.False);
        Assert.That(leader.SetEditable(true), Is.False);
        Assert.That(leader.TrySetTarget(90, 3), Is.False);
        Assert.That(leader.HasChanges, Is.False);
    }

    [Test]
    public void LockRejectsInputAndDropsWithoutDiscardingTheDraft()
    {
        var station = CreateStation();
        station.TrySetTarget(30.25, 3.125);
        station.FieldsChanged += () => Assert.Fail("Locked input changed fields.");
        station.ManualEdit += () => Assert.Fail("Locked input triggered an edit.");

        Assert.That(station.SetEditable(false), Is.True);
        Assert.That(station.SetEditable(false), Is.False);
        station.UpdateText("45", "7");
        Assert.That(station.TrySetTarget(90, 4), Is.False);
        Assert.That(station.SetEditable(true), Is.True);

        Assert.That(station.HasChanges, Is.True);
        Assert.That(station.Preview.Coordinates, Is.EqualTo((30.25, 3.125)));
        Assert.That(station.Coordinates.BearingText, Is.EqualTo("030"));
        Assert.That(station.Coordinates.RangeText, Is.EqualTo("3.1"));
    }

    [Test]
    public void IncompleteInputKeepsLastPreviewButCannotResolveATarget()
    {
        var station = CreateStation();
        station.UpdateText("45", "4");
        station.UpdateText("-", "4");

        Assert.That(station.Coordinates.BearingText, Is.EqualTo("-"));
        Assert.That(station.Preview.Coordinates, Is.EqualTo((45d, 4d)));
        Assert.That(station.Coordinates.TryGetTarget(0, out _), Is.False);
    }

    [TestCase("045", "3.1", 45, 3.125)]
    [TestCase("030", "4", 30.25, 4)]
    public void EditingOneFieldPreservesTheOtherPreciseCoordinate(
        string bearing, string range, double expectedBearing, double expectedRange)
    {
        var station = CreateStation();
        station.TrySetTarget(30.25, 3.125);

        station.UpdateText(bearing, range);

        Assert.That(station.Preview.Coordinates, Is.EqualTo((expectedBearing, expectedRange)));
    }

    [Test]
    public void TurnAcrossNorthUpdatesPreviewBeforeFocusedBearingText()
    {
        var station = CreateStation(stored: RelativeToBow, headingDegrees: 359);
        int fieldUpdates = 0;
        station.FieldsChanged += () => fieldUpdates++;
        station.ManualEdit += () => Assert.Fail("A turn is not a manual edit.");

        station.FollowHeading(RelativeToBow, 1, editingBearing: true);
        Assert.That(station.Preview.Coordinates.bearingDegrees, Is.EqualTo(1));
        Assert.That(station.Coordinates.BearingText, Is.EqualTo("359"));
        Assert.That(fieldUpdates, Is.Zero);

        station.FollowHeading(RelativeToBow, 1, editingBearing: false);
        Assert.That(station.Coordinates.BearingText, Is.EqualTo("001"));
        Assert.That(fieldUpdates, Is.EqualTo(1));
        Assert.That(station.HasChanges, Is.False);
    }

    [Test]
    public void TurnDoesNotReplaceAnEditedGridBearing()
    {
        var station = CreateStation(stored: RelativeToBow);
        station.UpdateText("120", "3");

        station.FollowHeading(RelativeToBow, 80, editingBearing: false);

        Assert.That(station.Coordinates.BearingText, Is.EqualTo("120"));
        Assert.That(station.Preview.Coordinates, Is.EqualTo((120d, 3d)));
        Assert.That(station.HasChanges, Is.True);
    }

    [Test]
    public void ManualEditUpdatesPreviewBeforeNotifyingFieldsThenPlot()
    {
        var station = CreateStation();
        var notifications = new List<string>();
        station.FieldsChanged += () =>
        {
            Assert.That(station.Preview.Coordinates, Is.EqualTo((90d, 3d)));
            notifications.Add("fields");
        };
        station.ManualEdit += () => notifications.Add("plot");

        station.TrySetTarget(90, 3);
        station.UpdateText(station.Coordinates.BearingText, station.Coordinates.RangeText);
        Assert.That(station.TrySetTarget(90, 0), Is.False);

        Assert.That(notifications, Is.EqualTo(new[] { "fields", "plot" }));
    }
}
