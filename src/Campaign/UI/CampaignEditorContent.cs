using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Plot;
using ExtendedFormationEditor.UI;
using ExtendedFormationEditor.UI.Generators;
using ExtendedFormationEditor.UI.Plot;
using Noesis;
using Input = UnityEngine.Input;
using KeyCode = UnityEngine.KeyCode;

namespace ExtendedFormationEditor.Campaign.UI;

/// <summary>Local editing controls inside the native campaign formation window.</summary>
internal sealed class CampaignEditorContent
{
    private const string InactiveNotice = "Read only. Reopen this formation to edit.";
    private readonly FormationPlot plot;
    private readonly FormationPanel panel;
    private readonly TextBlock heading = new();
    private readonly TextBlock notice = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock validation = new() { TextWrapping = TextWrapping.Wrap };
    private int completionFrame;

    // The native window measures its content inside a scroll viewer.
    internal Grid Root { get; } = new() { Width = 960, Height = 420, Focusable = true };
    internal CampaignFormationSession Session { get; }
    internal StationSnapping Snapping { get; }

    internal CampaignEditorContent(FrameworkElement resources, string name,
        CampaignFormationSession session, StationSnapping snapping, Action<Exception> onCommandError)
    {
        Session = session;
        Snapping = snapping;
        plot = new FormationPlot(resources, snapping, () => true);
        var navigation = new EditorFieldNavigation(Root);
        var generator = new GeneratorPanel(resources, navigation, SetValidation, onCommandError);
        panel = new FormationPanel(resources, Header(name), Footer(), navigation, generator);
        panel.BindPlot(plot);
        AddPanes(resources);
        ShowStations();

        if (session.IsActive)
        {
            EnableEditing();
        }
        else
        {
            MakeReadOnly();
        }
    }

    private StackPanel Header(string name)
    {
        var header = new StackPanel { Margin = new Thickness(EditorStyle.CellMargin) };
        header.Children.Add(new TextBlock { Text = name, FontSize = 16 });
        header.Children.Add(heading);

        return header;
    }

    private StackPanel Footer()
    {
        var footer = new StackPanel { Margin = new Thickness(EditorStyle.CellMargin) };
        footer.Children.Add(validation);
        footer.Children.Add(notice);

        return footer;
    }

    private void AddPanes(FrameworkElement resources)
    {
        Root.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(46, GridUnitType.Star)
        });
        Root.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(54, GridUnitType.Star)
        });
        Root.Children.Add(new Border
        {
            BorderBrush = resources.TryFindResource("Brush.Border.Normal") as Brush,
            BorderThickness = new Thickness(0, 0, EditorStyle.SeparatorThickness, 0),
            Child = plot.Root
        });

        Grid.SetColumn(panel.Root, 1);
        Root.Children.Add(panel.Root);
    }

    private void ShowStations()
    {
        var editing = Session.Editing;
        foreach (var station in editing.Stations)
        {
            panel.Stations.AddStation(station);
        }

        plot.ShowAssignments(editing.Stations, editing.SelectedReference, editing.HeadingDegrees);
    }

    private void EnableEditing()
    {
        notice.Text = "Completed edits save automatically.";
        Session.Editing.LayoutChanged += plot.OnDraftChanged;
        panel.Generator.Bind(Session.Editing, Session.TryGenerateLayout);
        panel.Stations.FieldLostFocus += FinishEdit;
        panel.Generator.EditFinished += FinishEdit;
        plot.StationDropped += FinishEdit;
        Root.PreviewKeyDown += HandleTab;
    }

    private void HandleTab(object sender, KeyEventArgs key)
    {
        // Use the routed key event here rather than polling Tab in the live game loop.
        if (key.Key != Key.Tab || panel.Navigation.FocusedField == null ||
            Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
            Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
        {
            return;
        }

        key.Handled = true;
        bool backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        panel.Navigation.MoveFieldFocus(backwards);
    }

    private void SetValidation(string message) => validation.Text = message;

    private void FinishEdit()
    {
        if (panel.Generator.ValidationError != null)
        {
            Session.CancelPendingEdit();
            return;
        }

        completionFrame = UnityEngine.Time.frameCount;
        SetValidation(Session.CompleteEdit() ?? string.Empty);
    }

    internal bool SubmitPendingEdit()
    {
        // Clicking Close can blur a field on press but dispose the model only on release.
        // Let Noesis finish both events before the plugin's next update can submit anything.
        if (!Session.HasPendingEdit || !Root.IsLoaded ||
            completionFrame == UnityEngine.Time.frameCount ||
            Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
        {
            return false;
        }

        return Session.SubmitPendingEdit();
    }

    internal void MakeReadOnly(string message = InactiveNotice)
    {
        Disconnect();
        notice.Text = message;
        SetValidation(string.Empty);
        panel.Generator.Root.IsEnabled = false;
        foreach (var station in Session.Editing.Stations)
        {
            if (!station.IsLeader)
            {
                panel.Stations.RefreshEditability(station);
                plot.UpdateFollowerStyle(station);
            }
        }
    }

    internal void Disconnect()
    {
        Session.Retire();
        panel.Stations.FieldLostFocus -= FinishEdit;
        panel.Generator.EditFinished -= FinishEdit;
        plot.StationDropped -= FinishEdit;
        Root.PreviewKeyDown -= HandleTab;
        Session.Editing.LayoutChanged -= plot.OnDraftChanged;
        panel.Generator.Unbind();
        panel.Navigation.ReleaseFocus();
        plot.CancelDrag();
    }

    internal void FollowHeading(float headingDegrees)
    {
        Session.Editing.HeadingDegrees = headingDegrees;
        string bearing = Polar.FormatBearing(headingDegrees);
        heading.Text = $"Planned heading: {bearing}°  ·  Relative to bow";
        plot.FollowHeading(headingDegrees);
    }
}
