using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>Shared column layout and spacing in logical pixels.</summary>
internal static class EditorStyle
{
    internal const float PanelInset = 6;
    internal const float ControlSpacing = 6;
    internal const float SeparatorThickness = 1;

    // Adjacent cells each contribute half of the gap between controls.
    internal const float CellMargin = ControlSpacing / 2;
    internal const float NumberColumnWidth = 102 + 2 * CellMargin;

    internal static void AddColumn(Grid row, UIElement content, GridLength width)
    {
        Grid.SetColumn(content, row.ColumnDefinitions.Count);
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        row.Children.Add(content);
    }
}
