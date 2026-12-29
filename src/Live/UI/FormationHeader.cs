using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.UI;
using Noesis;

namespace ExtendedFormationEditor.Live.UI;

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
    private FormationNameDraft nameDraft;

    internal StackPanel Root { get; } = new() { Focusable = true };
    internal Grid Controls { get; }
    internal TextBox NameField { get; } = new()
    {
        Margin = new Thickness(EditorStyle.CellMargin),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        ToolTip = "Formation name"
    };

    private TextBlock Details { get; } = new()
    {
        Margin = new Thickness(EditorStyle.CellMargin),
        TextWrapping = TextWrapping.Wrap
    };

    internal FormationHeader(
        Action<BearingReference> changeReference, Action<Exception> onCommandError)
    {
        this.onCommandError = onCommandError;
        Controls = FormationControls(changeReference);
        Root.Children.Add(Controls);
        Root.Children.Add(Details);
        NameField.TextChanged += (_, _) =>
        {
            if (nameDraft != null)
            {
                nameDraft.Text = NameField.Text;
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

    internal void Load(FormationNameDraft name)
    {
        nameDraft = name;
        NameField.IsEnabled = name != null;
        NameField.Text = name?.Text ?? "Formation unavailable";
        Details.Text = "";
    }

    internal void Refresh(string navigation)
    {
        // Avoid resetting the caret on every live update.
        if (NameField.Text != nameDraft.Text)
        {
            NameField.Text = nameDraft.Text;
        }

        if (Details.Text != navigation)
        {
            Details.Text = navigation;
        }
    }
}
