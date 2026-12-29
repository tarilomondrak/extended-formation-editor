using System;
using System.Collections.Generic;
using System.Linq;
using ExtendedFormationEditor.Core.Generators;

namespace ExtendedFormationEditor.Core.Editing;

/// <summary>Local editing state shared by the station list, plot and generators.</summary>
internal sealed class FormationSession
{
    internal IReadOnlyList<EditableStation> Stations { get; }
    internal BearingReference SelectedReference { get; }
    internal float HeadingDegrees { get; set; }
    internal bool HasEditableFollowers => Stations.Any(station => station.IsEditable);
    internal bool HasStationChanges => Stations.Any(station => station.HasChanges);

    internal event Action LayoutChanged;

    internal FormationSession(IEnumerable<EditableStation> stations,
        BearingReference selectedReference, float headingDegrees)
    {
        Stations = stations.ToList().AsReadOnly();
        SelectedReference = selectedReference;
        HeadingDegrees = headingDegrees;
    }

    /// <summary>Apply a complete local proposal to the participants used to generate it.</summary>
    internal bool TrySetLayout(IReadOnlyList<EditableStation> followers, GeneratedLayout layout,
        out string error)
    {
        if (!layout.IsValid)
        {
            error = layout.ErrorMessage;
            return false;
        }

        // The count alone cannot detect two ships exchanging lock states.
        var eligible = Stations.Where(station => station.IsEditable);
        if (!eligible.SequenceEqual(followers))
        {
            error = "The editable followers changed. Generate the layout again.";
            return false;
        }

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
        // Synchronous field callbacks must see the whole layout, not a partially updated plot.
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
