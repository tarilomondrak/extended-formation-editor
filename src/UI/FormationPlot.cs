using System;
using System.Collections.Generic;
using System.Linq;
using ExtendedFormationEditor.Core;
using Noesis;
using SeapowerUI;

namespace ExtendedFormationEditor.UI;

/// <summary>North-up plot for selecting and dragging station drafts.</summary>
internal sealed class FormationPlot
{
    private readonly PlotGrid grid;
    private readonly Canvas overlay = new();
    private readonly Dictionary<StationPreview, StationMarker> markers = new();
    private readonly StationHighlight highlight = new();
    private readonly StationDrag drag;
    private readonly Brush highlightBrush;
    private readonly Brush followerBrush;
    private readonly Brush lockedBrush;
    private readonly HeadingArrow arrow;
    private readonly StationSnapping snapping;
    private readonly Canvas canvas = new()
    {
        Margin = new Thickness(EditorStyle.PanelInset),
        ClipToBounds = true,
        Focusable = true,
        Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0))
    };

    private StationMarker activeMarker;
    private PlotScale scale = PlotScale.Default;
    private float headingDegrees;
    private float radiusPixels;

    internal Grid Root { get; } = new();
    internal event Action<EditableStation> BearingFocusRequested;

    internal FormationPlot(MainGameView host, StationSnapping snapping)
    {
        this.snapping = snapping;
        AddPlotLayout(host.TryFindResource("Brush.Border.Normal") as Brush);
        grid = new PlotGrid(canvas, host.TryFindResource("Brush.TextBox.Foreground") as Brush);
        grid.SetScale(scale);

        highlightBrush = host.TryFindResource("Brush.Foreground.Highlight") as Brush;
        followerBrush = host.TryFindResource("Brush.Button.BackgroundOver") as Brush;
        lockedBrush = host.TryFindResource("Brush.Foreground.Normal") as Brush;
        arrow = new HeadingArrow(highlightBrush);
        canvas.Children.Add(overlay);

        drag = new StationDrag(canvas, overlay, PositionStations, FinishDrag);
        canvas.MouseLeftButtonDown += (_, click) =>
        {
            canvas.Focus();
            click.Handled = true;
        };
        canvas.SizeChanged += (_, _) => Resize();
    }

    private void AddPlotLayout(Brush separator)
    {
        var controls = new SnappingControls(snapping, separator);
        Root.RowDefinitions.Add(new RowDefinition
        {
            Height = new GridLength(1, GridUnitType.Star)
        });
        Root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Root.Children.Add(canvas);
        Grid.SetRow(controls.Root, 1);
        Root.Children.Add(controls.Root);
    }

    internal void ClearStations()
    {
        drag.Cancel();
        activeMarker = null;
        highlight.Hide();
        markers.Clear();
        overlay.Children.Clear();
        SetScale(PlotScale.Default);
    }

    internal void ShowAssignments(IEnumerable<EditableStation> stations, float headingDegrees)
    {
        this.headingDegrees = headingDegrees;
        overlay.Children.Add(arrow.Root);
        // Draw the bearing line behind the ships and the selection dot above them.
        overlay.Children.Add(highlight.BearingLine);
        foreach (EditableStation station in stations)
        {
            AddMarker(station);
        }

        overlay.Children.Add(highlight.Marker);
        SetScale(PlotScale.Fit(markers.Values.Select(marker => marker.RangeNm)));
        PositionStations();
    }

    private void AddMarker(EditableStation station)
    {
        var marker = new StationMarker(
            station.Ship.DisplayNameShort, highlightBrush, station.IsLeader, station.Preview);
        markers.Add(station.Preview, marker);
        if (!station.IsLeader)
        {
            UpdateFollowerStyle(station);
        }

        marker.BindInput(station, drag, () => BearingFocusRequested?.Invoke(station));
        overlay.Children.Add(marker.Root);
    }

    private void FinishDrag(EditableStation station, MarkerDrag movement)
    {
        if (radiusPixels <= 0)
        {
            return;
        }

        var projection = new PlotProjection(scale, radiusPixels);
        var target = movement.Target(projection, headingDegrees, snapping);
        if (station.TrySetTarget(target.bearingDegrees, target.rangeNm))
        {
            BearingFocusRequested?.Invoke(station);
        }
    }

    internal void UpdateFollowerStyle(EditableStation station)
    {
        StationMarker marker = markers[station.Preview];
        Brush brush = station.IsEditable ? followerBrush : lockedBrush;
        marker.StyleFollower(brush, station.IsEditable);
    }

    internal void HighlightStation(StationPreview preview)
    {
        drag.Cancel();
        if (preview == null || !markers.TryGetValue(preview, out activeMarker))
        {
            activeMarker = null;
            highlight.Hide();
            return;
        }

        if (radiusPixels > 0)
        {
            highlight.ShowAt(activeMarker);
        }
    }

    internal void FollowHeading(float headingDegrees)
    {
        if (this.headingDegrees != headingDegrees)
        {
            this.headingDegrees = headingDegrees;
            PositionStations();
        }
    }

    internal void ExpandAfterEdit()
    {
        if (markers.Count == 0)
        {
            return;
        }

        double farthestNm = markers.Values.Max(marker => marker.RangeNm);
        PlotScale expanded = scale.ExpandToInclude(farthestNm);
        if (expanded.RadiusNm > scale.RadiusNm)
        {
            SetScale(expanded);
            PositionStations();
        }
    }

    private void SetScale(PlotScale scale)
    {
        this.scale = scale;
        grid.SetScale(scale);
    }

    internal void OnDraftChanged()
    {
        // A keyboard edit made during capture takes precedence over the pending drop.
        drag.Cancel();
        PositionStations();
    }

    private void PositionStations()
    {
        if (radiusPixels <= 0 || markers.Count == 0)
        {
            return;
        }

        arrow.PointTo(headingDegrees, radiusPixels);
        var projection = new PlotProjection(scale, radiusPixels);
        foreach (StationMarker marker in markers.Values)
        {
            marker.Position(projection, headingDegrees);
        }

        drag.Preview(projection, headingDegrees, snapping);
        if (activeMarker != null)
        {
            highlight.ShowAt(activeMarker);
        }
    }

    private void Resize()
    {
        float centreX = canvas.ActualWidth / 2;
        float centreY = canvas.ActualHeight / 2;
        radiusPixels = grid.Resize(centreX, centreY);
        if (radiusPixels <= 0)
        {
            return;
        }

        // The overlay uses the leader as its origin, just like PlotProjection.
        Canvas.SetLeft(overlay, centreX);
        Canvas.SetTop(overlay, centreY);
        PositionStations();
    }
}
