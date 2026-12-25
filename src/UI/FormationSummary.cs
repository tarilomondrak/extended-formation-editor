using ExtendedFormationEditor.Core;
using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>Editable formation name and live, read-only navigation information.</summary>
internal sealed class FormationSummary
{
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

    internal FormationSummary()
    {
        NameField.TextChanged += (_, _) =>
        {
            if (NameDraft != null)
            {
                NameDraft.Text = NameField.Text;
            }
        };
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
