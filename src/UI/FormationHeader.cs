using System;
using ExtendedFormationEditor.Core;
using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>Formation name, bearing reference and live navigation readout.</summary>
internal sealed class FormationHeader
{
    private const int RelativeIndex = 0;
    private const int GridNorthIndex = 1;
    private readonly Action<Exception> onCommandError;
    private readonly ComboBox bearingReference = new()
    {
        Margin = new Thickness(EditorStyle.CellMargin),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        ItemsSource = new[] { "Relative to bow", "True / grid north" }
    };
    private int activeReferenceIndex = -1;

    internal Grid Controls { get; }
    internal TextBox NameField { get; } = new()
    {
        Margin = new Thickness(EditorStyle.CellMargin),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        ToolTip = "Formation name"
    };

    internal TextBlock Details { get; } = new()
    {
        Margin = new Thickness(EditorStyle.CellMargin),
        TextWrapping = TextWrapping.Wrap
    };

    internal FormationNameDraft NameDraft { get; private set; }

    internal FormationHeader(
        Action<BearingReference> changeReference, Action<Exception> onCommandError)
    {
        this.onCommandError = onCommandError;
        Controls = FormationControls(changeReference);
        NameField.TextChanged += (_, _) =>
        {
            if (NameDraft != null)
            {
                NameDraft.Text = NameField.Text;
            }
        };
    }

    private Grid FormationControls(Action<BearingReference> changeReference)
    {
        var controls = new Grid();
        EditorStyle.AddColumn(controls, NameField, new GridLength(1, GridUnitType.Star));
        // Align the reference selector with the two coordinate columns below it.
        var referenceWidth = new GridLength(2 * EditorStyle.NumberColumnWidth);
        EditorStyle.AddColumn(controls, bearingReference, referenceWidth);
        bearingReference.SelectionChanged += (_, _) => SelectReference(changeReference);

        return controls;
    }

    internal void SetBearingReference(BearingReference selected)
    {
        // Set the expected index first: Noesis also fires SelectionChanged for code updates.
        activeReferenceIndex = selected == BearingReference.RelativeToBow
            ? RelativeIndex : GridNorthIndex;
        bearingReference.SelectedIndex = activeReferenceIndex;
    }

    private void SelectReference(Action<BearingReference> changeReference)
    {
        int selectedIndex = bearingReference.SelectedIndex;
        if (selectedIndex < 0 || selectedIndex == activeReferenceIndex)
        {
            return;
        }

        try
        {
            changeReference(selectedIndex == RelativeIndex
                ? BearingReference.RelativeToBow
                : BearingReference.GridNorth);
        }
        catch (Exception exception)
        {
            onCommandError(exception);
        }

        // A successful load updates the active index. Restore it if edits blocked the switch.
        if (selectedIndex != activeReferenceIndex)
        {
            bearingReference.SelectedIndex = activeReferenceIndex;
        }
    }

    internal void Load(string name)
    {
        NameDraft = name == null ? null : new FormationNameDraft(name);
        NameField.IsEnabled = NameDraft != null;
        NameField.Text = name ?? "Formation unavailable";
        Details.Text = "";
    }

    internal void Refresh(string name, string navigation)
    {
        // Live updates must not reset the caret or overwrite a pending rename.
        if (!NameDraft.HasChanges && !NameField.IsKeyboardFocusWithin && NameDraft.Text != name)
        {
            Load(name);
        }

        if (Details.Text != navigation)
        {
            Details.Text = navigation;
        }
    }
}
