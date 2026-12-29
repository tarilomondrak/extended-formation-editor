using System;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Generators;
using Noesis;

namespace ExtendedFormationEditor.UI.Generators;

/// <summary>The host validates participants before assigning a pattern to local drafts.</summary>
internal delegate bool TryGenerateLayout(Func<int, GeneratedLayout> generate, out string error);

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
    private readonly Action<string> setStatus;
    private readonly Action<Exception> onCommandError;
    private FormationSession session;
    private TryGenerateLayout tryGenerateLayout;
    private IPatternPanel activePattern;
    private GeneratorFields fields;

    internal ScrollViewer Root { get; }
    internal string ValidationError { get; private set; }
    internal event Action EditFinished;

    internal GeneratorPanel(FrameworkElement resources, EditorFieldNavigation navigation,
        Action<string> setStatus, Action<Exception> onCommandError)
    {
        this.navigation = navigation;
        this.setStatus = setStatus;
        this.onCommandError = onCommandError;
        var content = new StackPanel();
        content.Children.Add(selector.Root);
        content.Children.Add(unavailableNotice);
        content.Children.Add(parameterHost);
        Root = EditorStyle.ScrollableContent(resources, content);
        selector.Selected += SelectPattern;
    }

    internal void Bind(FormationSession currentSession, TryGenerateLayout generate)
    {
        session = currentSession;
        tryGenerateLayout = generate;
        RefreshAvailability();
    }

    // A closing window must disconnect without moving focus back into its controls.
    internal void Unbind()
    {
        session = null;
        tryGenerateLayout = null;
    }

    internal void Reset()
    {
        // Clearing controls can synchronously move focus and raise field events.
        Unbind();
        ClearPattern();
        selector.ClearSelection();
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
        if (session == null)
        {
            return;
        }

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
        setStatus(ValidationError);
    }

    private void Regenerate()
    {
        if (session == null || activePattern == null)
        {
            return;
        }

        try
        {
            if (!tryGenerateLayout(activePattern.Generate, out string error))
            {
                ReportGenerationFailure(error);
                return;
            }

            activePattern.RememberParameters();
            ValidationError = null;
            setStatus(string.Empty);
        }
        catch (Exception exception)
        {
            onCommandError(exception);
        }
    }
}
