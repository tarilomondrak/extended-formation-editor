using System;
using Noesis;
using SeapowerUI;
using Window = SeapowerUI.Window;

namespace ExtendedFormationEditor.UI;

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

    internal FormationPanel Panel { get; }
    internal FormationPlot Plot { get; }
    internal bool HostIsLoaded => host == MainGameView.Instance && host.IsLoaded;

    internal event Action Closed;

    internal EditorWindow(MainGameView host, FormationPanel panel, FormationPlot plot)
    {
        this.host = host;
        Panel = panel;
        Plot = plot;

        float availableWidth = host.ActualWidth - RightMargin;
        float width = Math.Max(MinimumWidth, Math.Min(InitialWidth, availableWidth));
        float height = Math.Max(MinimumHeight, Math.Min(InitialHeight, host.ActualHeight));
        float top = Math.Max(0, Math.Min(InitialTop, host.ActualHeight - height));

        // Follow SeaPower.AlarmClock's window-host convention: the command opens
        // a native window using the game view's template and its own data context.
        window = new Window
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
        window.DataContext = window;
        window.OnClosed += (_, _) => Closed?.Invoke();
        window.Content = SplitLayout();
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
        Plot.Root.IsEnabled = enabled;
        Panel.SetEditingEnabled(enabled);
    }

    internal void Close()
    {
        window.CloseWindowNow();
    }
}
