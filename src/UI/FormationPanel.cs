using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.UI.Generators;
using Noesis;
using SeapowerUI;

namespace ExtendedFormationEditor.UI;

/// <summary>Composes the shared formation controls around the scrollable editor content.</summary>
internal sealed class FormationPanel
{
    // Each control contributes its own margin to the outer inset.
    private const float PanelMargin = EditorStyle.PanelInset - EditorStyle.CellMargin;

    private readonly TabControl tabs = new()
    {
        Margin = new Thickness(0, EditorStyle.ControlSpacing, 0, 0),
        BorderThickness = new Thickness(0),
        Padding = new Thickness(0),
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };
    private readonly TabItem stationsTab;
    private readonly Brush inactiveTabBrush;

    internal Grid Root { get; } = new() { Margin = new Thickness(PanelMargin) };
    internal FormationHeader Header { get; }
    internal FormationFooter Footer { get; }
    internal EditorFieldNavigation Navigation { get; }
    internal StationPanel Stations { get; }
    internal GeneratorPanel Generator { get; }

    internal event Action<Exception> CommandFailed;
    internal event Action<BearingReference> ReferenceRequested;
    internal event Action RevertRequested;
    internal event Action ApplyRequested;

    internal FormationPanel(MainGameView host)
    {
        Header = new FormationHeader(reference => ReferenceRequested?.Invoke(reference),
            ReportCommandError);
        Footer = new FormationFooter(() => RevertRequested?.Invoke(),
            () => ApplyRequested?.Invoke(), ReportCommandError);
        var fixedHeader = new StackPanel { Focusable = true };
        Navigation = new EditorFieldNavigation(Header.NameField, fixedHeader);
        Stations = new StationPanel(host, Navigation);

        fixedHeader.Children.Add(Header.Controls);
        fixedHeader.Children.Add(Header.Details);

        Generator = new GeneratorPanel(host, Navigation, Footer, ReportCommandError);
        inactiveTabBrush = host.TryFindResource("Brush.Window.BackgroundDark") as Brush;
        tabs.BorderBrush = host.TryFindResource("Brush.Border.Normal") as Brush;
        stationsTab = AddTab("Stations", Stations.Root);
        AddTab("Generate", Generator.Root);
        ConfigureTabs();

        AddRow(fixedHeader, GridLength.Auto);
        AddRow(tabs, new GridLength(1, GridUnitType.Star));
        AddRow(Footer.Root, GridLength.Auto);
    }

    private void ReportCommandError(Exception exception) => CommandFailed?.Invoke(exception);

    internal void SetEditingEnabled(bool enabled)
    {
        // Keep the tabs and Revert available while showing a stale draft.
        Header.Controls.IsEnabled = enabled;
        Stations.Root.IsEnabled = enabled;
        Generator.Root.IsEnabled = enabled;
        Footer.SetApplyEnabled(enabled);
    }

    private void ConfigureTabs()
    {
        // The outlined headers replace the native red stripe in this tab strip only.
        tabs.Resources = new ResourceDictionary
        {
            { "Brush.TabControl.Selected", new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)) }
        };
        tabs.SelectedIndex = 0;
        UpdateTabHeaders();
        tabs.SelectionChanged += OnTabChanged;
    }

    private Border TabHeader(string caption)
    {
        return new Border
        {
            Child = new TextBlock { Text = caption, FontSize = 12 },
            ClipToBounds = true,
            UseLayoutRounding = true,
            BorderBrush = tabs.BorderBrush,
            BorderThickness = new Thickness(1, 1, 1, 0),
            CornerRadius = new CornerRadius(3, 3, 0, 0),
            Padding = new Thickness(12, 5, 12, 5)
        };
    }

    private Grid TabContent(FrameworkElement content)
    {
        // Use a single filled strip to avoid a possible seam in the native border.
        var body = new Grid();
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        body.Children.Add(new Rectangle
        {
            Fill = tabs.BorderBrush,
            Height = EditorStyle.SeparatorThickness,
            Margin = new Thickness(0, 0, 0, EditorStyle.ControlSpacing),
            IsHitTestVisible = false
        });
        Grid.SetRow(content, 1);
        body.Children.Add(content);

        return body;
    }

    private TabItem AddTab(string caption, FrameworkElement content)
    {
        var tab = new TabItem
        {
            Header = TabHeader(caption),
            Content = TabContent(content),
            // Keep the gap inside the TabPanel slot so the right edge is not clipped.
            Padding = new Thickness(0, 0, EditorStyle.CellMargin, 0)
        };

        tabs.Items.Add(tab);

        return tab;
    }

    private void UpdateTabHeaders()
    {
        foreach (TabItem tab in tabs.Items)
        {
            var header = (Border)tab.Header;
            header.Background = tab.IsSelected ? null : inactiveTabBrush;
        }
    }

    private void OnTabChanged(object sender, SelectionChangedEventArgs change)
    {
        // Selection changes in dropdowns inside the tabs also bubble through this control.
        if (change.Source is TabControl source && source == tabs)
        {
            UpdateTabHeaders();
            Navigation.ShowParameters(!stationsTab.IsSelected);
            Stations.ClearSelection();
        }
    }

    internal void ShowStations()
    {
        tabs.SelectedIndex = 0;
    }

    internal void BindPlot(FormationPlot plot)
    {
        plot.StationSelected += SelectFromPlot;
        plot.SelectionCleared += Stations.ClearSelection;
        Stations.ActiveStationChanged += plot.HighlightStation;
        Stations.FieldLostFocus += plot.ExpandAfterEdit;
        Generator.EditFinished += plot.ExpandAfterEdit;
    }

    private void SelectFromPlot(EditableStation station)
    {
        if (!stationsTab.IsSelected)
        {
            Navigation.EndEditing();
        }

        Stations.SelectStation(station, focusBearing: stationsTab.IsSelected);
    }

    internal void ClearAssignments()
    {
        Stations.ClearStations();
        Generator.Bind(null);
    }

    internal void SetBearingReference(BearingReference selected, bool modeChanged)
    {
        Footer.SetWaypointWarning(modeChanged);
        Header.SetBearingReference(selected);
    }

    private void AddRow(FrameworkElement content, GridLength height)
    {
        Grid.SetRow(content, Root.RowDefinitions.Count);
        Root.RowDefinitions.Add(new RowDefinition { Height = height });
        Root.Children.Add(content);
    }
}
