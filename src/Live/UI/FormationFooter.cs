using System;
using ExtendedFormationEditor.UI;
using Noesis;

namespace ExtendedFormationEditor.Live.UI;

/// <summary>Shared waypoint warning, status and actions for the entire formation draft.</summary>
internal sealed class FormationFooter
{
    private readonly Action<Exception> onCommandError;
    private readonly Button applyButton;
    private readonly TextBlock waypointWarning = new()
    {
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(EditorStyle.CellMargin)
    };
    private readonly TextBlock status = new()
    {
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(EditorStyle.CellMargin)
    };

    internal StackPanel Root { get; } = new();

    internal FormationFooter(Action revert, Action apply, Action<Exception> onCommandError)
    {
        this.onCommandError = onCommandError;
        Root.Children.Add(waypointWarning);
        Root.Children.Add(status);
        applyButton = CreateButton("Apply", apply);
        Root.Children.Add(FooterButtons(revert));
    }

    internal void SetWaypointWarning(bool modeChanged)
    {
        waypointWarning.Text = modeChanged
            ? "Changing mode replaces waypoints for ALL followers on Apply."
            : "Apply replaces waypoints for edited ships only.";
    }

    internal void SetStatus(string message)
    {
        status.Text = message;
    }

    internal void SetApplyEnabled(bool enabled) => applyButton.IsEnabled = enabled;

    private StackPanel FooterButtons(Action revert)
    {
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        buttons.Children.Add(CreateButton("Revert", revert));
        buttons.Children.Add(applyButton);

        return buttons;
    }

    private Button CreateButton(string caption, Action action)
    {
        var button = new Button
        {
            Content = caption,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(EditorStyle.CellMargin),
            MinWidth = 94
        };

        // Noesis dispatches clicks outside Unity's Update callback. Catch failures here
        // so the editor can invalidate a partially applied batch and report the error.
        button.Click += (_, _) =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                onCommandError(exception);
            }
        };

        return button;
    }
}
