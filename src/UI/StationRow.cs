using ExtendedFormationEditor.Core;
using Noesis;
using SeaPower;

namespace ExtendedFormationEditor.UI;

/// <summary>Displays station coordinates and forwards numeric input to the draft.</summary>
internal sealed class StationRow
{
    private readonly TextBlock nameLine;
    private readonly string shipName;
    private readonly TextBox bearingField;
    private readonly TextBox rangeField;
    private bool updatingFields;

    private EditableStation Station { get; }
    private CoordinateDraft Coordinates => Station.Coordinates;

    internal StationRow(StationPanel panel, EditableStation station)
    {
        Station = station;
        shipName = ShipLabel(station.Ship);
        string shipClass = station.Ship is Vessel ? station.Ship.ClassNameShort : null;
        (nameLine, bearingField, rangeField) = panel.AddFields(
            shipName, shipClass,
            station.IsLeader ? "-" : Coordinates.BearingText,
            station.IsLeader ? "-" : Coordinates.RangeText,
            station.Preview, station.IsLeader);

        if (!station.IsLeader)
        {
            bearingField.TextChanged += (_, _) => UpdateDraft();
            bearingField.LostKeyboardFocus += (_, _) => FinishBearingEdit();
            rangeField.TextChanged += (_, _) => UpdateDraft();
            station.CoordinatesChanged += RefreshCoordinateFields;
            DisplayEditability();
        }
    }

    private static string ShipLabel(ObjectBase ship)
    {
        // Vessel variants include the pennant number in the full name (e.g. Cardiff D108).
        if (ship is Vessel && !string.IsNullOrWhiteSpace(ship.DisplayNameFull))
        {
            return ship.DisplayNameFull;
        }

        return ship.DisplayNameShort;
    }

    internal void SelectBearing()
    {
        bearingField.Focus();
        bearingField.SelectAll();
        bearingField.BringIntoView();
    }

    private void FinishBearingEdit()
    {
        Coordinates.FinishBearingEdit();
        RefreshCoordinateFields();
    }

    private void UpdateDraft()
    {
        if (!updatingFields)
        {
            Station.UpdateText(bearingField.Text, rangeField.Text);
        }
    }

    private void RefreshCoordinateFields()
    {
        // Both setters raise TextChanged. Never feed rounded display text back into the draft.
        updatingFields = true;
        try
        {
            if (bearingField.Text != Coordinates.BearingText)
            {
                bearingField.Text = Coordinates.BearingText;
            }

            if (rangeField.Text != Coordinates.RangeText)
            {
                rangeField.Text = Coordinates.RangeText;
            }
        }
        finally
        {
            updatingFields = false;
        }
    }

    internal void FollowHeading(float headingDegrees, TextBox focusedField)
    {
        bool editingBearing = bearingField == focusedField;
        Station.FollowHeading(headingDegrees, editingBearing);

        if (!Station.IsLeader && !editingBearing && bearingField.Text != Coordinates.BearingText)
        {
            RefreshCoordinateFields();
        }
    }

    internal void RefreshEditability(EditorFieldNavigation navigation)
    {
        if (navigation.FocusedField == bearingField || navigation.FocusedField == rangeField)
        {
            navigation.ReleaseFocus();
        }

        DisplayEditability();
    }

    private void DisplayEditability()
    {
        nameLine.Text = Station.IsEditable ? shipName : "Locked  /  " + shipName;
        bearingField.IsEnabled = Station.IsEditable;
        rangeField.IsEnabled = Station.IsEditable;
    }
}
