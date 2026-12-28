using System;
using Noesis;
using SeapowerUI;

namespace ExtendedFormationEditor.UI.Generators;

/// <summary>Routes deliberate pattern edits to the current session, never to live orders.</summary>
internal sealed class GeneratorPanel
{
    private readonly FormationSelector selector = new(
        new LineAheadPanel(), new LineAbreastPanel(), new EchelonPanel(),
        new VicPanel(), new CirclePanel(), new ArcPanel());
    private readonly TextBlock unavailableNotice = new()
    {
        Text = "No editable followers available.",
        Margin = new Thickness(EditorStyle.CellMargin),
        TextWrapping = TextWrapping.Wrap,
        Visibility = Visibility.Collapsed
    };
    private readonly Border parameterHost = new();
    private readonly EditorFieldNavigation navigation;
    private readonly FormationFooter footer;
    private readonly Action<Exception> onCommandError;
    private FormationSession session;
    private IPatternPanel activePattern;
    private GeneratorFields fields;

    internal ScrollViewer Root { get; }
    internal string ValidationError { get; private set; }
    internal event Action EditFinished;

    internal GeneratorPanel(MainGameView host, EditorFieldNavigation navigation,
        FormationFooter footer, Action<Exception> onCommandError)
    {
        this.navigation = navigation;
        this.footer = footer;
        this.onCommandError = onCommandError;
        var content = new StackPanel();
        content.Children.Add(selector.Root);
        content.Children.Add(unavailableNotice);
        content.Children.Add(parameterHost);
        Root = EditorStyle.ScrollableContent(host, content);
        selector.Selected += SelectPattern;
    }

    internal void Bind(FormationSession currentSession)
    {
        ClearPattern();
        selector.ClearSelection();
        session = currentSession;
        RefreshAvailability();
    }

    internal void RefreshAvailability()
    {
        bool available = session?.HasEditableFollowers == true;
        if (!available && parameterHost.IsKeyboardFocusWithin)
        {
            navigation.EndEditing();
        }

        selector.Root.IsEnabled = available;
        parameterHost.IsEnabled = available;
        unavailableNotice.Visibility = session != null && !available
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ClearPattern()
    {
        if (fields != null)
        {
            fields.Changed -= Regenerate;
            fields.EditFinished -= FinishEdit;
            fields = null;
        }

        navigation.ClearParameters();
        parameterHost.Child = null;
        activePattern = null;
        ValidationError = null;
    }

    private void SelectPattern(IPatternPanel pattern)
    {
        try
        {
            if (pattern != activePattern)
            {
                ClearPattern();
                MountPattern(pattern);
            }

            // Reselecting the same pattern deliberately replaces manual adjustments.
            Regenerate();
            FinishEdit();
        }
        catch (Exception exception)
        {
            onCommandError(exception);
        }
    }

    private void FinishEdit()
    {
        EditFinished?.Invoke();
    }

    private void MountPattern(IPatternPanel pattern)
    {
        activePattern = pattern;
        fields = new GeneratorFields(navigation, session.SelectedReference);
        pattern.CreateFields(fields);
        parameterHost.Child = fields.Root;
        // Populating controls can synchronously raise Noesis change events.
        fields.Changed += Regenerate;
        fields.EditFinished += FinishEdit;
    }

    private void ReportGenerationFailure(string error)
    {
        // The last follower can lock between polls. Keep any earlier parameter error.
        if (!session.HasEditableFollowers)
        {
            RefreshAvailability();
            return;
        }

        ValidationError = $"Generate: {error}";
        footer.SetStatus(ValidationError);
    }

    private void Regenerate()
    {
        if (session == null || activePattern == null)
        {
            return;
        }

        try
        {
            if (!session.TryGenerateLayout(activePattern.Generate, out string error))
            {
                ReportGenerationFailure(error);
                return;
            }

            activePattern.RememberParameters();
            ValidationError = null;
            footer.SetStatus(string.Empty);
        }
        catch (Exception exception)
        {
            onCommandError(exception);
        }
    }
}
