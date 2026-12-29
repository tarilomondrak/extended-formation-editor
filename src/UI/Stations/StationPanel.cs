using System;
using System.Collections.Generic;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.UI.Plot;
using Noesis;

namespace ExtendedFormationEditor.UI.Stations;

/// <summary>Manages the station list, fixed column headings and current selection.</summary>
internal sealed class StationPanel
{
    private readonly Dictionary<EditableStation, StationRow> rows = new();
    private readonly Brush highlightBrush;
    private readonly Brush activeRowBrush = StationHighlight.CreateRowBrush();
    private readonly StackPanel stationList = new();
    private readonly EditorFieldNavigation navigation;
    private readonly Grid columnHeadings = StationRow.CreateColumnHeadings();
    private EditableStation activeStation;

    internal EditableStation EditingBearing { get; private set; }

    internal Grid Root { get; } = new();
    internal event Action<StationPreview> ActiveStationChanged;
    internal event Action FieldLostFocus;

    internal StationPanel(FrameworkElement resources, EditorFieldNavigation navigation)
    {
        this.navigation = navigation;
        navigation.StationFieldFocusReleased += OnStationFieldFocusReleased;
        highlightBrush = resources.TryFindResource("Brush.Foreground.Highlight") as Brush;

        var viewer = ScrollableStations(resources);
        Root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Root.Children.Add(columnHeadings);
        Grid.SetRow(viewer, 1);
        Root.Children.Add(viewer);
    }

    internal void ClearStations()
    {
        navigation.ClearStationFields();
        ClearSelection();
        rows.Clear();
        stationList.Children.Clear();
    }

    internal void AddStation(EditableStation station)
    {
        var row = new StationRow(station, highlightBrush, navigation);
        row.FieldFocused += isBearing =>
        {
            EditingBearing = isBearing ? station : null;
            SetSelection(station);
        };
        row.FieldLostFocus += () => FieldLostFocus?.Invoke();

        rows.Add(station, row);
        stationList.Children.Add(row.Root);
    }

    internal void RefreshEditability(EditableStation station)
    {
        rows[station].RefreshEditability(navigation);
        if (!station.IsEditable && activeStation == station)
        {
            ClearSelection();
        }
    }

    private void OnStationFieldFocusReleased()
    {
        EditingBearing = null;
        ClearSelection();
    }

    internal void SelectStation(EditableStation station, bool focusBearing)
    {
        // Moving focus may synchronously clear the previous selection.
        if (focusBearing)
        {
            rows[station].SelectBearing();
        }

        SetSelection(station);
    }

    internal void ClearSelection() => SetSelection(null);

    private void SetSelection(EditableStation station)
    {
        if (activeStation == station)
        {
            return;
        }

        if (activeStation != null)
        {
            rows[activeStation].Root.Background = null;
        }

        activeStation = station;
        if (station != null)
        {
            rows[station].Root.Background = activeRowBrush;
        }

        ActiveStationChanged?.Invoke(station?.Preview);
    }

    private ScrollViewer ScrollableStations(FrameworkElement resources)
    {
        var viewer = EditorStyle.ScrollableContent(resources, stationList);

        // The header stays outside the scrolling area. Match its right inset to the
        // actual space taken by the scrollbar, including at different UI scales.
        viewer.SizeChanged += (_, _) => AlignHeader(viewer);
        stationList.SizeChanged += (_, _) => AlignHeader(viewer);

        return viewer;
    }

    private void AlignHeader(ScrollViewer viewer)
    {
        float rightInset = Math.Max(0, viewer.ActualWidth - stationList.ActualWidth);
        columnHeadings.Margin = new Thickness(0, 0, rightInset, 0);
    }
}
