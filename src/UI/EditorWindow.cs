using System;
using Noesis;
using SeapowerUI;
using Window = SeapowerUI.Window;

namespace ExtendedFormationEditor.UI;

/// <summary>Hosts the editor panes in Sea Power's draggable, resizable native window.</summary>
internal sealed class EditorWindow
{
    private const float InitialWidth = 1000;
    private const float MinimumWidth = 760;
    private readonly MainGameView host;
    private readonly Window window;

    internal StationPanel Stations { get; }
    internal FormationPlot Plot { get; }
    internal bool HostIsLoaded => host == MainGameView.Instance && host.IsLoaded;

    internal EditorWindow(
            MainGameView host, StationPanel stations, FormationPlot plot, Action onClosed)
    {
        this.host = host;
        Stations = stations;
        Plot = plot;
        float width = Math.Max(MinimumWidth, Math.Min(InitialWidth, host.ActualWidth - 30));

        // Follow SeaPower.AlarmClock's window-host convention: the command opens
        // a native window using the game view's template and its own data context.
        window = new Window
        {
            Header = Plugin.DisplayName,
            Width = width,
            Height = 460,
            CanResize = true,
            MinWidth = MinimumWidth,
            MinHeight = 340,
            X = Math.Max(0, host.ActualWidth - width - 30),
            Y = 90,
            Closable = true,
            Template = (ControlTemplate)host.TryFindResource("WindowLayoutNoScroll")
        };
        window.DataContext = window;
        window.OnClosed += (_, _) => onClosed();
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
            MinWidth = 380
        });

        var plotPane = new Border
        {
            BorderBrush = host.TryFindResource("Brush.Border.Normal") as Brush,
            BorderThickness = new Thickness(0, 0, EditorStyle.SeparatorThickness, 0),
            Child = Plot.Root
        };
        layout.Children.Add(plotPane);
        Grid.SetColumn(Stations.Root, 1);
        layout.Children.Add(Stations.Root);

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

    internal void Close()
    {
        window.CloseWindowNow();
    }
}
