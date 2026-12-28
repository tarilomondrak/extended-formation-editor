using System;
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

    internal Grid Root { get; }
    private EditableStation Station { get; }
    private CoordinateDraft Coordinates => Station.Coordinates;

    internal event Action<bool> FieldFocused;
    internal event Action FieldLostFocus;

    internal StationRow(EditableStation station, Brush highlightBrush,
        EditorFieldNavigation navigation)
    {
        Station = station;
        shipName = ShipLabel(station.Ship);
        nameLine = Label(shipName, margin: 0);
        if (highlightBrush != null)
        {
            nameLine.Foreground = highlightBrush;
        }

        bool isLeader = station.IsLeader;
        bearingField = EditorStyle.CreateNumberField(
            isLeader ? "-" : Coordinates.BearingText, !isLeader);
        rangeField = EditorStyle.CreateNumberField(
            isLeader ? "-" : Coordinates.RangeText, !isLeader);
        Root = StationColumns(CreateShipLabel(), bearingField, rangeField);

        if (!isLeader)
        {
            BindFollower(navigation);
        }
    }

    private void BindFollower(EditorFieldNavigation navigation)
    {
        // Register once: a follower can return to formation while the window is open.
        RegisterField(navigation, bearingField, isBearing: true);
        RegisterField(navigation, rangeField, isBearing: false);
        bearingField.LostKeyboardFocus += (_, _) => FinishBearingEdit();
        Station.FieldsChanged += RefreshCoordinateFields;
        DisplayEditability();
    }

    private void RegisterField(EditorFieldNavigation navigation, TextBox field, bool isBearing)
    {
        navigation.RegisterStationField(field);
        field.GotKeyboardFocus += (_, _) => FieldFocused?.Invoke(isBearing);
        field.LostKeyboardFocus += (_, _) => FieldLostFocus?.Invoke();
        field.TextChanged += (_, _) => UpdateDraft();
    }

    internal static Grid CreateColumnHeadings()
    {
        return StationColumns(
            Label("Ship"),
            Label("Bearing (°)", TextAlignment.Center),
            Label("Range (NM)", TextAlignment.Center));
    }

    // Star sizing gives the ship name all space left after the two numeric columns.
    private static Grid StationColumns(UIElement ship, UIElement bearing, UIElement range)
    {
        var row = new Grid();
        EditorStyle.AddColumn(row, ship, new GridLength(1, GridUnitType.Star));
        EditorStyle.AddColumn(row, bearing, new GridLength(EditorStyle.NumberColumnWidth));
        EditorStyle.AddColumn(row, range, new GridLength(EditorStyle.NumberColumnWidth));

        return row;
    }

    private StackPanel CreateShipLabel()
    {
        var label = new StackPanel
        {
            Margin = new Thickness(EditorStyle.CellMargin),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = shipName
        };
        label.Children.Add(Station.IsLeader ? WithLeaderIcon(nameLine) : nameLine);

        string shipClass = Station.Ship is Vessel ? Station.Ship.ClassNameShort : null;
        if (!string.IsNullOrWhiteSpace(shipClass))
        {
            label.Children.Add(Label(shipClass, margin: 0));
            label.ToolTip = $"{shipName}\n{shipClass}";
        }

        return label;
    }

    private static Grid WithLeaderIcon(TextBlock name)
    {
        // Reserve room for the crown even when a long ship name is trimmed.
        var line = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        var crown = new Noesis.Path
        {
            Width = 14,
            Height = 14,
            Margin = new Thickness(0, 0, EditorStyle.ControlSpacing, 0),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "Formation leader",
            Stroke = name.Foreground,
            StrokeThickness = 1.2f,
            Data = Geometry.Parse("M1,3 L4,6 7,1 10,6 13,3 12,10 2,10 Z M2,13 L12,13")
        };
        EditorStyle.AddColumn(line, crown, GridLength.Auto);
        EditorStyle.AddColumn(line, name, new GridLength(1, GridUnitType.Star));

        return line;
    }

    private static TextBlock Label(
        string text, TextAlignment alignment = TextAlignment.Left,
        float margin = EditorStyle.CellMargin)
    {
        return new TextBlock
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            TextAlignment = alignment,
            Margin = new Thickness(margin),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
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
