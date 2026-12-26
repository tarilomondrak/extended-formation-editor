using System;
using ExtendedFormationEditor.Core;
using Noesis;
using SeapowerUI;

namespace ExtendedFormationEditor.UI;

/// <summary>Composes the shared formation controls around the scrollable editor content.</summary>
internal sealed class FormationPanel
{
    // Each control contributes its own margin to the outer inset.
    private const float PanelMargin = EditorStyle.PanelInset - EditorStyle.CellMargin;

    internal Grid Root { get; } = new() { Margin = new Thickness(PanelMargin) };
    internal FormationHeader Header { get; }
    internal FormationFooter Footer { get; }
    internal EditorFieldNavigation Navigation { get; }
    internal StationPanel Stations { get; }

    internal FormationPanel(MainGameView host, Action<Exception> onCommandError,
        Action<BearingReference> changeReference, Action revert, Action apply)
    {
        Header = new FormationHeader(changeReference, onCommandError);
        Footer = new FormationFooter(revert, apply, onCommandError);
        var fixedHeader = new StackPanel { Focusable = true };
        Navigation = new EditorFieldNavigation(Header.NameField, fixedHeader);
        Stations = new StationPanel(host, Navigation);

        fixedHeader.Children.Add(Header.Controls);
        fixedHeader.Children.Add(Header.Details);
        fixedHeader.Children.Add(Stations.ColumnHeadings);
        Stations.RightInsetChanged += inset => fixedHeader.Margin = new Thickness(0, 0, inset, 0);

        AddRow(fixedHeader, GridLength.Auto);
        AddRow(Stations.Viewer, new GridLength(1, GridUnitType.Star));
        AddRow(Footer.Root, GridLength.Auto);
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
