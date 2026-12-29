using System;
using Noesis;

namespace ExtendedFormationEditor.UI.Plot;

/// <summary>Right-aligned zoom controls separated by the plot's divider brush.</summary>
internal sealed class ZoomControls
{
    private const float StepButtonWidth = 34;
    private readonly Button zoomOut = new() { Content = "−", Width = StepButtonWidth };
    private readonly Button reset = new() { Content = "Reset Zoom" };
    private readonly Button zoomIn = new() { Content = "+", Width = StepButtonWidth };

    internal Border Root { get; }

    internal ZoomControls(Brush separator, Action onZoomOut, Action onReset, Action onZoomIn)
    {
        zoomOut.Click += (_, _) => onZoomOut();
        reset.Click += (_, _) => onReset();
        zoomIn.Click += (_, _) => onZoomIn();

        Root = new Border
        {
            BorderBrush = separator,
            BorderThickness = new Thickness(0, 0, 0, EditorStyle.SeparatorThickness),
            Padding = new Thickness(EditorStyle.PanelInset),
            Child = ButtonGroup(separator)
        };
    }

    private StackPanel ButtonGroup(Brush separator)
    {

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        buttons.Children.Add(zoomOut);
        buttons.Children.Add(new Border
        {
            BorderBrush = separator,
            BorderThickness = new Thickness(
                EditorStyle.SeparatorThickness, 0, EditorStyle.SeparatorThickness, 0),
            Child = reset
        });
        buttons.Children.Add(zoomIn);

        return buttons;
    }

    internal void SetEnabled(bool canZoomOut, bool canReset, bool canZoomIn)
    {
        zoomOut.IsEnabled = canZoomOut;
        reset.IsEnabled = canReset;
        zoomIn.IsEnabled = canZoomIn;
    }
}
