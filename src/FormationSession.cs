using System;
using System.Collections.Generic;
using System.Linq;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Generators;
using SeaPower;

namespace ExtendedFormationEditor;

/// <summary>One set of pending edits shared by the station list and plot.</summary>
internal sealed class FormationSession
{
    internal FormationSnapshot Snapshot { get; }
    internal FormationNameDraft Name { get; }
    internal BearingReference SelectedReference { get; }
    internal IReadOnlyList<EditableStation> Stations { get; }
    internal float HeadingDegrees { get; private set; }
    internal bool Invalidated { get; private set; }

    internal bool ReferenceChanged => SelectedReference != Snapshot.StoredReference;
    internal bool HasEditableFollowers => Stations.Any(station => station.IsEditable);
    internal bool HasStationChanges => Stations.Any(station => station.HasChanges);
    internal bool HasChanges => ReferenceChanged || Name.HasChanges || HasStationChanges;

    internal event Action<EditableStation> EditabilityChanged;
    internal event Action LayoutChanged;

    internal FormationSession(UnitFormation formation, BearingReference? previewReference = null,
        FormationNameDraft pendingName = null)
    {
        Snapshot = new FormationSnapshot(formation);
        Name = pendingName ?? new FormationNameDraft(formation.Name);
        SelectedReference = previewReference ?? Snapshot.StoredReference;
        HeadingDegrees = Snapshot.HeadingDegrees;
        Stations = LoadStations();
    }

    private IReadOnlyList<EditableStation> LoadStations()
    {
        // Stable ordering keeps the game's follower order for both rows and batch targets.
        var leaderFirst = Snapshot.Formation.Stations
            .OrderByDescending(station => station == Snapshot.Leader);
        var stations = new List<EditableStation>();
        foreach (Station station in leaderFirst)
        {
            if (station.UnitObject == null)
            {
                continue;
            }

            stations.Add(new EditableStation(station, Snapshot, SelectedReference, HeadingDegrees));
        }

        return stations;
    }

    // Keep pending edits visible after a failed command, but never retry a partial batch.
    internal void Invalidate() => Invalidated = true;

    internal void Refresh(EditableStation editingBearing, bool editingName)
    {
        // Sample once so the summary, numeric fields and plot agree during a turn.
        HeadingDegrees = Snapshot.HeadingDegrees;
        if (!editingName)
        {
            Name.FollowLiveName(Snapshot.Formation.Name);
        }

        foreach (EditableStation station in Stations)
        {
            RefreshEditability(station);
            station.FollowHeading(HeadingDegrees, station == editingBearing && station.IsEditable);
        }
    }

    private void RefreshEditability(EditableStation station)
    {
        if (station.RefreshEditability())
        {
            EditabilityChanged?.Invoke(station);
        }
    }

    private bool CanGenerate => !Invalidated && FormationSnapshot.CanOpen(Snapshot.Formation) &&
        Snapshot.IsCurrent();

    /// <summary>Count and update the same ordered followers, without issuing orders.</summary>
    internal bool TryGenerateLayout(Func<int, GeneratedLayout> generate, out string error)
    {
        error = "Formation changed. Click Revert to reload it.";
        if (!CanGenerate)
        {
            return false;
        }

        var followers = CollectFollowers();
        if (followers.Count == 0)
        {
            error = "No editable followers.";
            return false;
        }

        GeneratedLayout layout = generate(followers.Count);
        if (!layout.IsValid)
        {
            error = layout.ErrorMessage;
            return false;
        }

        if (!CanGenerate || followers.Any(station => !station.CanStillEdit(Snapshot)))
        {
            return false;
        }

        return TrySetLayout(followers, layout, out error);
    }

    private List<EditableStation> CollectFollowers()
    {
        // A lock may have changed since the last live-state poll.
        var followers = new List<EditableStation>();
        foreach (EditableStation station in Stations)
        {
            RefreshEditability(station);
            if (station.IsEditable)
            {
                followers.Add(station);
            }
        }

        return followers;
    }

    private bool TrySetLayout(IReadOnlyList<EditableStation> followers, GeneratedLayout layout,
        out string error)
    {
        var drafts = followers.Select(station => station.Coordinates).ToList();
        if (!CoordinateDraft.TrySetTargets(drafts, layout.Positions))
        {
            error = "The layout does not match the editable followers.";
            return false;
        }

        RefreshLayout(followers);
        error = null;

        return true;
    }

    private void RefreshLayout(IReadOnlyList<EditableStation> followers)
    {
        // Finish the local batch before Noesis callbacks can observe any changed fields.
        foreach (EditableStation follower in followers)
        {
            follower.RefreshPreview();
        }

        foreach (EditableStation follower in followers)
        {
            follower.NotifyFieldsChanged();
        }

        LayoutChanged?.Invoke();
    }
}
