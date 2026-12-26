using System;
using System.Collections.Generic;
using ExtendedFormationEditor.Core;
using Noesis;
using SeapowerUI;

namespace ExtendedFormationEditor.UI;

/// <summary>Builds the leader and follower rows and highlights the selected station.</summary>
internal sealed class StationPanel
{
    private readonly Dictionary<EditableStation, StationRow> rows = new();
    private readonly Brush highlightBrush;
    private readonly Brush activeRowBrush = StationHighlight.CreateRowBrush();
    private readonly StackPanel stationList = new();
    private readonly EditorFieldNavigation navigation;
    private Grid activeRow;

    internal Grid ColumnHeadings { get; }
    internal ScrollViewer Viewer { get; }
    internal event Action<float> RightInsetChanged;
    internal event Action<StationPreview> ActiveStationChanged;
    internal event Action FieldLostFocus;

    internal StationPanel(MainGameView host, EditorFieldNavigation navigation)
    {
        this.navigation = navigation;
        navigation.FocusReleased += () => HighlightRow(null, null);
        highlightBrush = host.TryFindResource("Brush.Foreground.Highlight") as Brush;

        ColumnHeadings = StationColumns(
            Label("Ship"),
            Label("Bearing (°)", TextAlignment.Center),
            Label("Range (NM)", TextAlignment.Center));
        Viewer = ScrollableStations(host);
    }

    internal void ClearStations()
    {
        navigation.ClearFields();
        rows.Clear();
        stationList.Children.Clear();
    }

    internal void AddStation(EditableStation station)
    {
        rows.Add(station, new StationRow(this, station));
    }

    internal StationRow RowFor(EditableStation station) => rows[station];

    internal (TextBlock nameLine, TextBox bearingField, TextBox rangeField) AddFields(
        string name, string shipClass, string bearing, string range,
        StationPreview preview, bool isLeader)
    {
        TextBlock nameLine = HighlightedName(name);
        StackPanel shipLabel = ShipLabel(nameLine, shipClass, isLeader);
        TextBox bearingField = CreateNumberField(bearing, !isLeader);
        TextBox rangeField = CreateNumberField(range, !isLeader);
        Grid row = StationColumns(shipLabel, bearingField, rangeField);

        // Register once: a follower can return to formation while the window is open.
        if (!isLeader)
        {
            RegisterEditableField(bearingField, row, preview);
            RegisterEditableField(rangeField, row, preview);
        }

        stationList.Children.Add(row);

        return (nameLine, bearingField, rangeField);
    }

    private TextBlock HighlightedName(string name)
    {
        TextBlock label = Label(name, margin: 0);
        if (highlightBrush != null)
        {
            label.Foreground = highlightBrush;
        }

        return label;
    }

    private static StackPanel ShipLabel(TextBlock nameLine, string shipClass, bool isLeader)
    {
        var label = new StackPanel
        {
            Margin = new Thickness(EditorStyle.CellMargin),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = nameLine.Text
        };
        label.Children.Add(isLeader ? WithLeaderIcon(nameLine) : nameLine);

        if (!string.IsNullOrWhiteSpace(shipClass))
        {
            label.Children.Add(Label(shipClass, margin: 0));
            label.ToolTip = $"{nameLine.Text}\n{shipClass}";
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

    private static TextBox CreateNumberField(string text, bool editable)
    {
        return new TextBox
        {
            Text = text,
            IsEnabled = editable,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(EditorStyle.CellMargin),
            TextAlignment = TextAlignment.Center
        };
    }

    private void RegisterEditableField(TextBox field, Grid row, StationPreview preview)
    {
        navigation.RegisterField(field);
        field.GotKeyboardFocus += (_, _) => HighlightRow(row, preview);
        field.LostKeyboardFocus += (_, _) => FieldLostFocus?.Invoke();
    }

    private void HighlightRow(Grid row, StationPreview preview)
    {
        if (activeRow != null)
        {
            activeRow.Background = null;
        }

        activeRow = row;
        if (row != null)
        {
            row.Background = activeRowBrush;
        }

        ActiveStationChanged?.Invoke(preview);
    }

    private ScrollViewer ScrollableStations(MainGameView host)
    {
        var viewer = new ScrollViewer
        {
            Content = stationList,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Template = (ControlTemplate)host.TryFindResource("WindowScrollView"),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        // The header stays outside the scrolling area. Match its right inset to the
        // actual space taken by the scrollbar, including at different UI scales.
        viewer.SizeChanged += (_, _) => AlignHeader(viewer);
        stationList.SizeChanged += (_, _) => AlignHeader(viewer);

        return viewer;
    }

    private void AlignHeader(ScrollViewer viewer)
    {
        float rightInset = Math.Max(0, viewer.ActualWidth - stationList.ActualWidth);
        RightInsetChanged?.Invoke(rightInset);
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
}
