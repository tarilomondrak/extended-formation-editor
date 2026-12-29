using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.UI;
using ExtendedFormationEditor.UI.Generators;
using ExtendedFormationEditor.UI.Plot;
using Noesis;
using SeapowerUI;
using Window = SeapowerUI.Window;

namespace ExtendedFormationEditor.Live.UI;

/// <summary>Hosts the editor panes in Sea Power's draggable, resizable native window.</summary>
internal sealed class EditorWindow
{
    private const float InitialWidth = 1000;
    private const float InitialHeight = 460;
    private const float MinimumWidth = 760;
    private const float MinimumHeight = 340;
    private const float MinimumFormationPaneWidth = 380;
    private const float RightMargin = 30;
    private const float InitialTop = 90;
    private readonly MainGameView host;
    private readonly Window window;

    internal FormationHeader Header { get; }
    internal FormationFooter Footer { get; }
    internal FormationPanel Panel { get; }
    internal FormationPlot Plot { get; }
    internal bool HostIsLoaded => host == MainGameView.Instance && host.IsLoaded;

    internal event Action Closed;
    internal event Action<Exception> CommandFailed;
    internal event Action<BearingReference> ReferenceRequested;
    internal event Action RevertRequested;
    internal event Action ApplyRequested;

    internal EditorWindow(MainGameView host, FormationPlot plot)
    {
        this.host = host;
        Plot = plot;
        Header = new FormationHeader(reference => ReferenceRequested?.Invoke(reference),
            ReportCommandError);
        Footer = new FormationFooter(() => RevertRequested?.Invoke(),
            () => ApplyRequested?.Invoke(), ReportCommandError);

        var navigation = new EditorFieldNavigation(Header.Root);
        navigation.RegisterNameField(Header.NameField);
        var generator = new GeneratorPanel(host, navigation, Footer.SetStatus, ReportCommandError);
        Panel = new FormationPanel(host, Header.Root, Footer.Root, navigation, generator);
        Panel.BindPlot(plot);
        window = CreateWindow();
    }

    private void ReportCommandError(Exception exception) => CommandFailed?.Invoke(exception);

    private Window CreateWindow()
    {
        float availableWidth = host.ActualWidth - RightMargin;
        float width = Math.Max(MinimumWidth, Math.Min(InitialWidth, availableWidth));
        float height = Math.Max(MinimumHeight, Math.Min(InitialHeight, host.ActualHeight));
        float top = Math.Max(0, Math.Min(InitialTop, host.ActualHeight - height));

        // Follow SeaPower.AlarmClock's window-host convention: the command opens
        // a native window using the game view's template and its own data context.
        var nativeWindow = new Window
        {
            Header = Plugin.DisplayName,
            Width = width,
            Height = height,
            CanResize = true,
            MinWidth = MinimumWidth,
            MinHeight = MinimumHeight,
            X = Math.Max(0, availableWidth - width),
            Y = top,
            Closable = true,
            Template = (ControlTemplate)host.TryFindResource("WindowLayoutNoScroll")
        };
        nativeWindow.DataContext = nativeWindow;
        nativeWindow.OnClosed += (_, _) => Closed?.Invoke();
        nativeWindow.Content = SplitLayout();

        return nativeWindow;
    }

    private Grid SplitLayout()
    {
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(46, GridUnitType.Star)
        });
        layout.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(54, GridUnitType.Star),
            MinWidth = MinimumFormationPaneWidth
        });

        var plotPane = new Border
        {
            BorderBrush = host.TryFindResource("Brush.Border.Normal") as Brush,
            BorderThickness = new Thickness(0, 0, EditorStyle.SeparatorThickness, 0),
            Child = Plot.Root
        };
        layout.Children.Add(plotPane);
        Grid.SetColumn(Panel.Root, 1);
        layout.Children.Add(Panel.Root);

        return layout;
    }

    internal void Show()
    {
        WindowHostCommands.OpenWindowCommand.Execute(window, host);
    }

    internal void BringToFront()
    {
        window.Manager?.BringToFront(window);
    }

    internal void SetEditingEnabled(bool enabled)
    {
        // Leave tabs and Revert accessible when the current draft becomes stale.
        Plot.Root.IsEnabled = enabled;
        Header.Controls.IsEnabled = enabled;
        Panel.SetEditingEnabled(enabled);
        Footer.SetApplyEnabled(enabled);
    }

    internal void Close()
    {
        window.CloseWindowNow();
    }
}
