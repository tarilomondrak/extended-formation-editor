using System;
using ExtendedFormationEditor.Core;
using Noesis;
using SeaPower;
using Vector3 = UnityEngine.Vector3;

namespace ExtendedFormationEditor.UI;

/// <summary>Connects one assigned station and its draft to the numeric editor fields.</summary>
internal sealed class StationRow
{
    private readonly TextBlock nameLine;
    private readonly string shipName;
    private readonly TextBox bearingField;
    private readonly TextBox rangeField;
    private bool updatingFields;
    private float previewHeadingDegrees;

    internal event Action DraftChanged;
    internal StationPreview Preview { get; }
    internal bool IsEditable { get; private set; }
    internal Station Station { get; }
    internal ObjectBase Ship { get; }
    internal Vector3 OriginalPosition { get; }
    internal StationDraft Draft { get; }

    // A ship taking independent orders must not silently drop its pending edit from Apply.
    internal bool HasChanges => Draft.HasChanges;

    internal StationRow(
        StationPanel panel, Station station, FormationSnapshot snapshot,
        BearingReference selectedReference, float headingDegrees)
    {
        previewHeadingDegrees = headingDegrees;
        Station = station;
        Ship = station.UnitObject;
        OriginalPosition = station.StationPosition;
        shipName = ShipLabel();

        BearingReference stored = StoredReference(snapshot);
        double offsetDegrees = Polar.FrameOffsetDegrees(stored, selectedReference, headingDegrees);
        Draft = new StationDraft(OriginalPosition.x, OriginalPosition.z, offsetDegrees);
        Preview = new StationPreview(Draft, stored, selectedReference, headingDegrees);
        bool isLeader = station == snapshot.Leader;
        (nameLine, bearingField, rangeField) = AddFields(panel, isLeader);
        if (!isLeader)
        {
            SetEditable(snapshot.CanEdit(station));
        }
    }

    private (TextBlock, TextBox, TextBox) AddFields(StationPanel panel, bool isLeader)
    {
        string shipClass = Ship is Vessel ? Ship.ClassNameShort : null;
        var (name, bearing, range) = panel.AddStation(
            shipName, shipClass,
            isLeader ? "-" : Draft.BearingText, isLeader ? "-" : Draft.RangeText,
            Preview, isLeader);

        if (!isLeader)
        {
            bearing.TextChanged += (_, _) => UpdateDraft(bearing.Text, range.Text);
            range.TextChanged += (_, _) => UpdateDraft(bearing.Text, range.Text);
        }

        return (name, bearing, range);
    }

    internal void SelectBearing()
    {
        bearingField.Focus();
        bearingField.SelectAll();
        bearingField.BringIntoView();
    }

    internal void FinishDrag(double bearingDegrees, double rangeNm)
    {
        if (!IsEditable || !Draft.TrySetDragTarget(bearingDegrees, rangeNm))
        {
            return;
        }

        DisplayDragTarget();
        RefreshPreview();
        SelectBearing();
    }

    private void DisplayDragTarget()
    {
        // Both setters raise TextChanged. Do not feed rounded display text back into the draft.
        updatingFields = true;
        try
        {
            bearingField.Text = Draft.BearingText;
            rangeField.Text = Draft.RangeText;
        }
        finally
        {
            updatingFields = false;
        }
    }

    private void UpdateDraft(string bearing, string range)
    {
        // Heading updates already changed the draft before refreshing the field.
        if (updatingFields || (Draft.BearingText == bearing && Draft.RangeText == range))
        {
            return;
        }

        if (Draft.BearingText != bearing)
        {
            Draft.BearingText = bearing;
        }

        if (Draft.RangeText != range)
        {
            Draft.RangeText = range;
        }

        RefreshPreview();
    }

    private void RefreshPreview()
    {
        Preview.Refresh(previewHeadingDegrees);
        DraftChanged?.Invoke();
    }

    private string ShipLabel()
    {
        // Vessel variants include the pennant number in the full name (e.g. Cardiff D108).
        string name = Ship.DisplayNameShort;
        if (Ship is Vessel && !string.IsNullOrWhiteSpace(Ship.DisplayNameFull))
        {
            name = Ship.DisplayNameFull;
        }

        return name;
    }

    private BearingReference StoredReference(FormationSnapshot snapshot)
    {
        // Sea Power can override the formation's rotation for an individual station.
        var rotation = Station.rotationOverride;
        if (!rotation.enabled)
        {
            return snapshot.StoredReference;
        }

        return rotation.rotates ? BearingReference.RelativeToBow : BearingReference.GridNorth;
    }

    internal void FollowHeading(
        FormationSnapshot snapshot, BearingReference selectedReference,
        float headingDegrees, TextBox focusedField)
    {
        if (Station == snapshot.Leader || Ship == null || Station.UnitObject != Ship)
        {
            return;
        }

        BearingReference stored = StoredReference(snapshot);
        if (stored == selectedReference)
        {
            return;
        }

        // The target follows the turn even while the user has the bearing field focused.
        if (previewHeadingDegrees != headingDegrees)
        {
            previewHeadingDegrees = headingDegrees;
            Preview.Refresh(headingDegrees);
        }

        if (bearingField == focusedField)
        {
            return;
        }

        Draft.FollowHeading(Polar.FrameOffsetDegrees(stored, selectedReference, headingDegrees));
        if (bearingField.Text != Draft.BearingText)
        {
            bearingField.Text = Draft.BearingText;
        }
    }

    internal bool RefreshEditability(FormationSnapshot snapshot, StationPanel panel)
    {
        if (Station == snapshot.Leader)
        {
            return false;
        }

        bool editable = CanEditNow(snapshot);
        if (editable == IsEditable)
        {
            return false;
        }

        if (panel.FocusedField == bearingField || panel.FocusedField == rangeField)
        {
            panel.ReleaseFocus();
        }

        SetEditable(editable);
        return true;
    }

    private void SetEditable(bool editable)
    {
        IsEditable = editable;
        nameLine.Text = editable ? shipName : "Locked  /  " + shipName;
        bearingField.IsEnabled = editable;
        rangeField.IsEnabled = editable;
    }

    internal bool CanStillEdit(FormationSnapshot snapshot) => IsEditable && CanEditNow(snapshot);

    private bool CanEditNow(FormationSnapshot snapshot)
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
