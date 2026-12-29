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

    internal static ScrollViewer ScrollableContent(
        FrameworkElement resources, FrameworkElement content)
    {
        return new ScrollViewer
        {
            Content = content,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Template = (ControlTemplate)resources.TryFindResource("WindowScrollView"),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }

    internal static TextBox CreateNumberField(string text, bool editable = true)
    {
        return new TextBox
        {
            Text = text,
            IsEnabled = editable,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(CellMargin),
            TextAlignment = TextAlignment.Center
        };
    }

    internal static void AddColumn(Grid row, UIElement content, GridLength width)
    {
        Grid.SetColumn(content, row.ColumnDefinitions.Count);
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        row.Children.Add(content);
    }
}
