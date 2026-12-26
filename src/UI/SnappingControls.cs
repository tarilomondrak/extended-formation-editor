using System;
using System.Globalization;
using System.Linq;
using ExtendedFormationEditor.Core;
using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>Plot footer. Changing preferences never edits an existing station draft.</summary>
internal sealed class SnappingControls
{
    private static readonly int[] BearingStepsDegrees = { 5, 10, 15, 30, 45, 90 };
    private static readonly double[] RangeStepsNm = { 0.5, 1, 2, 5, 10 };
    private readonly StationSnapping snapping;
    private readonly CheckBox enabled = new() { Content = "Snap" };
    private readonly ComboBox bearing = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox range = new() { HorizontalAlignment = HorizontalAlignment.Stretch };

    internal Border Root { get; }

    internal SnappingControls(StationSnapping snapping, Brush separator)
    {
        this.snapping = snapping;
        InitializeSelections();
        Root = new Border
        {
            BorderBrush = separator,
            BorderThickness = new Thickness(0, EditorStyle.SeparatorThickness, 0, 0),
            Padding = new Thickness(EditorStyle.PanelInset),
            Child = Layout()
        };
    }

    private void InitializeSelections()
    {
        bearing.ItemsSource = BearingStepsDegrees.Select(step => step + "°").ToArray();
        range.ItemsSource = RangeStepsNm.Select(step =>
            step.ToString(CultureInfo.InvariantCulture) + " NM").ToArray();
        bearing.SelectedIndex = Array.IndexOf(BearingStepsDegrees, snapping.BearingStepDegrees);
        range.SelectedIndex = Array.IndexOf(RangeStepsNm, snapping.RangeStepNm);
        enabled.IsChecked = snapping.Enabled;
        SetEnabled(snapping.Enabled);

        enabled.Checked += (_, _) => SetEnabled(true);
        enabled.Unchecked += (_, _) => SetEnabled(false);
        bearing.SelectionChanged += (_, _) => UpdateSteps();
        range.SelectionChanged += (_, _) => UpdateSteps();
    }

    private void SetEnabled(bool value)
    {
        snapping.Enabled = value;
        bearing.IsEnabled = value;
        range.IsEnabled = value;
    }

    private void UpdateSteps()
    {
        if (bearing.SelectedIndex >= 0 && range.SelectedIndex >= 0)
        {
            snapping.BearingStepDegrees = BearingStepsDegrees[bearing.SelectedIndex];
            snapping.RangeStepNm = RangeStepsNm[range.SelectedIndex];
        }
    }

    private Grid Layout()
    {
        var row = new Grid();
        enabled.VerticalAlignment = VerticalAlignment.Center;
        AddColumn(row, enabled);

        // The gap takes spare space once both dropdowns reach their preferred widths.
        row.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(1, GridUnitType.Star)
        });
        AddColumn(row, Label("Bearing"));
        AddColumn(row, bearing, preferredWidth: 80);
        AddColumn(row, Label("Range"));
        AddColumn(row, range, preferredWidth: 104);

        return row;
    }

    private static void AddColumn(Grid row, FrameworkElement control, float preferredWidth = 0)
    {
        var column = new ColumnDefinition { Width = GridLength.Auto };
        if (preferredWidth > 0)
        {
            column.Width = new GridLength(preferredWidth, GridUnitType.Star);
            column.MaxWidth = preferredWidth;
        }

        Grid.SetColumn(control, row.ColumnDefinitions.Count);
        row.ColumnDefinitions.Add(column);
        row.Children.Add(control);
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(EditorStyle.ControlSpacing, 0, EditorStyle.ControlSpacing, 0)
    };
}
