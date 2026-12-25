namespace ExtendedFormationEditor.UI;

/// <summary>Shared layout measurements in logical pixels. Sea Power supplies the typography.</summary>
internal static class EditorStyle
{
    internal const float PanelInset = 6;
    internal const float ControlSpacing = 6;
    internal const float SeparatorThickness = 1;

    // Adjacent cells each contribute half of the gap between controls.
    internal const float CellMargin = ControlSpacing / 2;
}
