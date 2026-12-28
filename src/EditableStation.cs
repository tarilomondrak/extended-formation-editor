using System;
using ExtendedFormationEditor.Core;
using SeaPower;
using Vector3 = UnityEngine.Vector3;

namespace ExtendedFormationEditor;

/// <summary>
/// One occupied station in the editing session. The leader and locked followers remain
/// part of the session even when they cannot accept coordinate changes.
/// </summary>
internal sealed class EditableStation
{
    private readonly FormationSnapshot snapshot;
    private float previewHeadingDegrees;

    internal Station Station { get; }
    internal ObjectBase Ship { get; }
    internal Vector3 OriginalPosition { get; }
    internal CoordinateDraft Coordinates { get; }
    internal StationPreview Preview { get; }
    internal bool IsLeader => Station == snapshot.Leader;
    internal bool IsEditable { get; private set; }

    // Independent orders can lock a ship without discarding its pending edit.
    internal bool HasChanges => Coordinates.HasChanges;
    internal event Action FieldsChanged;
    internal event Action ManualEdit;

    internal EditableStation(Station station, FormationSnapshot snapshot,
        BearingReference selectedReference, float headingDegrees)
    {
        this.snapshot = snapshot;
        Station = station;
        Ship = station.UnitObject;
        OriginalPosition = station.StationPosition;
        IsEditable = snapshot.CanEdit(station);
        previewHeadingDegrees = headingDegrees;

        BearingReference stored = StoredReference();
        double offsetDegrees = Polar.FrameOffsetDegrees(stored, selectedReference, headingDegrees);
        Coordinates = new CoordinateDraft(
            OriginalPosition.x, OriginalPosition.z, offsetDegrees, selectedReference);
        Preview = new StationPreview(Coordinates, stored, selectedReference, headingDegrees);
    }

    internal void UpdateText(string bearing, string range)
    {
        if (!IsEditable || (Coordinates.BearingText == bearing && Coordinates.RangeText == range))
        {
            return;
        }

        // Assigning either field replaces its precise value with the typed text.
        if (Coordinates.BearingText != bearing)
        {
            Coordinates.BearingText = bearing;
        }

        if (Coordinates.RangeText != range)
        {
            Coordinates.RangeText = range;
        }

        FinishManualEdit();
    }

    internal bool TrySetTarget(double bearingDegrees, double rangeNm)
    {
        if (!IsEditable || !Coordinates.TrySetTarget(bearingDegrees, rangeNm))
        {
            return false;
        }

        FinishManualEdit();
        return true;
    }

    private void FinishManualEdit()
    {
        RefreshPreview();
        NotifyFieldsChanged();
        ManualEdit?.Invoke();
    }

    internal void RefreshPreview() => Preview.Refresh(previewHeadingDegrees);

    internal void NotifyFieldsChanged() => FieldsChanged?.Invoke();

    private BearingReference StoredReference()
    {
        // Sea Power can override the formation's rotation for an individual station.
        var rotation = Station.rotationOverride;
        if (!rotation.enabled)
        {
            return snapshot.StoredReference;
        }

        return rotation.rotates ? BearingReference.RelativeToBow : BearingReference.GridNorth;
    }

    internal void FollowHeading(float headingDegrees, bool editingBearing)
    {
        if (IsLeader || Ship == null || Station.UnitObject != Ship)
        {
            return;
        }

        BearingReference stored = StoredReference();
        if (stored == Preview.Reference)
        {
            return;
        }

        // Follow the turn on the plot without replacing text under the user's caret.
        if (previewHeadingDegrees != headingDegrees)
        {
            previewHeadingDegrees = headingDegrees;
            Preview.Refresh(headingDegrees);
        }

        if (!editingBearing)
        {
            double offsetDegrees = Polar.FrameOffsetDegrees(
                stored, Preview.Reference, headingDegrees);
            string previousBearing = Coordinates.BearingText;
            Coordinates.FollowHeading(offsetDegrees);
            if (Coordinates.BearingText != previousBearing)
            {
                NotifyFieldsChanged();
            }
        }
    }

    internal bool RefreshEditability()
    {
        bool editable = !IsLeader && CanEditNow();
        if (editable == IsEditable)
        {
            return false;
        }

        IsEditable = editable;
        return true;
    }

    internal bool CanStillEdit(FormationSnapshot currentSnapshot)
    {
        return snapshot == currentSnapshot && IsEditable && CanEditNow();
    }

    private bool CanEditNow()
    {
        UnitFormation formation = snapshot.Formation;

        // Exact equality detects external edits, even ones too small to display.
        return formation.Stations.Contains(Station) &&
            Ship != null &&
            Station.UnitObject == Ship &&
            Ship.Formation == formation &&
            snapshot.CanEdit(Station) &&
            OriginalPosition.Equals(Station.StationPosition);
    }
}
