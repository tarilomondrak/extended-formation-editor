using System;
using System.Collections.Generic;
using System.Linq;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Generators;
using SeaPower;

namespace ExtendedFormationEditor.Live;

/// <summary>Connects one editing session to its original live formation and ships.</summary>
internal sealed class LiveFormationSession
{
    internal FormationSnapshot Snapshot { get; }
    internal FormationNameDraft Name { get; }
    internal IReadOnlyList<LiveStation> LiveStations { get; }
    internal FormationSession Editing { get; }
    internal bool Invalidated { get; private set; }

    internal bool ReferenceChanged => Editing.SelectedReference != Snapshot.StoredReference;
    internal bool HasChanges => ReferenceChanged || Name.HasChanges || Editing.HasStationChanges;

    internal event Action<EditableStation> EditabilityChanged;

    internal LiveFormationSession(UnitFormation formation,
        BearingReference? previewReference = null, FormationNameDraft pendingName = null)
    {
        Snapshot = new FormationSnapshot(formation);
        Name = pendingName ?? new FormationNameDraft(formation.Name);
        BearingReference reference = previewReference ?? Snapshot.StoredReference;
        float headingDegrees = Snapshot.HeadingDegrees;

        LiveStations = LoadStations(reference, headingDegrees);
        Editing = new FormationSession(
            LiveStations.Select(station => station.Editing), reference, headingDegrees);
    }

    private IReadOnlyList<LiveStation> LoadStations(
        BearingReference reference, float headingDegrees)
    {
        // Stable ordering keeps the game's follower order for both rows and batch targets.
        var leaderFirst = Snapshot.Formation.Stations
            .OrderByDescending(station => station == Snapshot.Leader);
        var stations = new List<LiveStation>();
        foreach (Station station in leaderFirst)
        {
            if (station.UnitObject == null)
            {
                continue;
            }

            stations.Add(new LiveStation(station, Snapshot, reference, headingDegrees));
        }

        return stations;
    }

    // Keep pending edits visible after a failed command, but never retry a partial batch.
    internal void Invalidate() => Invalidated = true;

    internal void Refresh(EditableStation editingBearing, bool editingName)
    {
        // Sample once so the summary, numeric fields and plot agree during a turn.
        Editing.HeadingDegrees = Snapshot.HeadingDegrees;
        if (!editingName)
        {
            Name.FollowLiveName(Snapshot.Formation.Name);
        }

        foreach (LiveStation station in LiveStations)
        {
            RefreshEditability(station);
            bool bearingFocused = station.Editing == editingBearing && station.Editing.IsEditable;
            station.FollowHeading(Editing.HeadingDegrees, bearingFocused);
        }
    }

    private void RefreshEditability(LiveStation station)
    {
        if (station.RefreshEditability())
        {
            EditabilityChanged?.Invoke(station.Editing);
        }
    }

    private bool CanGenerate => !Invalidated && FormationSnapshot.CanOpen(Snapshot.Formation) &&
        Snapshot.IsCurrent();

    /// <summary>Revalidate the original participants before changing their local drafts.</summary>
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

        var editableFollowers = followers.Select(station => station.Editing).ToList();

        return Editing.TrySetLayout(editableFollowers, layout, out error);
    }

    private List<LiveStation> CollectFollowers()
    {
        // A lock may have changed since the last live-state poll.
        var followers = new List<LiveStation>();
        foreach (LiveStation station in LiveStations)
        {
            RefreshEditability(station);
            if (station.Editing.IsEditable)
            {
                followers.Add(station);
            }
        }

        return followers;
    }
}
