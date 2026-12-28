using System;
using System.Collections.Generic;
using System.Linq;
using ExtendedFormationEditor.Core;
using Noesis;
using SeaPower;
using SeapowerUI;

namespace ExtendedFormationEditor.UI;

/// <summary>North-up plot for selecting and dragging station drafts.</summary>
internal sealed class FormationPlot
{
    private readonly PlotGrid grid;
    private readonly ZoomControls zoom;
    private readonly SnappingControls snappingControls;
    private readonly Canvas overlay = new();
    private readonly Dictionary<StationPreview, StationMarker> markers = new();
    private readonly StationHighlight highlight;
    private readonly StationDrag drag;
    private readonly Brush highlightBrush;
    private readonly Brush followerBrush;
    private readonly Brush lockedBrush;
    private readonly HeadingArrow arrow;
    private readonly StationSnapping snapping;
    private readonly Canvas canvas = new()
    {
        // Leave the vertical inset inside the canvas for the two-line selection readout.
        Margin = new Thickness(EditorStyle.PanelInset, 0, EditorStyle.PanelInset, 0),
        ClipToBounds = true,
        Focusable = true,
        Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0))
    };

    private StationMarker activeMarker;
    private PlotScale scale = PlotScale.Default;
    private BearingReference reference;
    private float headingDegrees;
    private float radiusPixels;

    internal Grid Root { get; } = new();
    internal event Action<EditableStation> StationSelected;
    internal event Action SelectionCleared;

    internal FormationPlot(MainGameView host, StationSnapping snapping)
    {
        this.snapping = snapping;
        var separator = host.TryFindResource("Brush.Border.Normal") as Brush;
        zoom = new ZoomControls(separator, ZoomOut, ResetZoom, ZoomIn);
        grid = new PlotGrid(canvas, host.TryFindResource("Brush.TextBox.Foreground") as Brush);
        highlight = new StationHighlight(grid);
        snappingControls = new SnappingControls(snapping, separator);
        snappingControls.Changed += UpdateGridLayout;
        AddPlotLayout();

        highlightBrush = host.TryFindResource("Brush.Foreground.Highlight") as Brush;
        followerBrush = host.TryFindResource("Brush.Button.BackgroundOver") as Brush;
        lockedBrush = host.TryFindResource("Brush.Foreground.Normal") as Brush;
        arrow = new HeadingArrow(highlightBrush);
        canvas.Children.Add(overlay);

        drag = new StationDrag(canvas, overlay, PositionStations, FinishDrag);
        canvas.MouseLeftButtonDown += (_, click) =>
        {
            canvas.Focus();
            SelectionCleared?.Invoke();
            click.Handled = true;
        };
        canvas.PreviewMouseWheel += OnMouseWheel;
        canvas.SizeChanged += (_, _) => RedrawGrid();
        UpdateGridLayout();
    }

    private void AddPlotLayout()
    {
        Root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Root.RowDefinitions.Add(new RowDefinition
        {
            Height = new GridLength(1, GridUnitType.Star)
        });
        Root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Root.Children.Add(zoom.Root);
        Grid.SetRow(canvas, 1);
        Root.Children.Add(canvas);
        Grid.SetRow(snappingControls.Root, 2);
        Root.Children.Add(snappingControls.Root);
    }

    internal void CancelDrag() => drag.Cancel();

    internal void ClearStations()
    {
        drag.Cancel();
        activeMarker = null;
        highlight.Hide();
        markers.Clear();
        overlay.Children.Clear();
        zoom.SetEnabled(false, false, false);
    }

    internal void ShowAssignments(IEnumerable<EditableStation> stations,
        BearingReference reference, float headingDegrees)
    {
        this.reference = reference;
        this.headingDegrees = headingDegrees;
        overlay.Children.Add(arrow.Root);
        // Put both guides behind ships, with the selection dot and readout above them.
        overlay.Children.Add(highlight.RangeRing);
        overlay.Children.Add(highlight.BearingLine);
        foreach (EditableStation station in stations)
        {
            AddMarker(station);
        }

        overlay.Children.Add(highlight.Marker);
        overlay.Children.Add(highlight.Readout);
        ResetZoom();
    }

    private void AddMarker(EditableStation station)
    {
        var marker = new StationMarker(
            station.Ship.DisplayNameShort, highlightBrush, station.IsLeader, station.Preview);
        markers.Add(station.Preview, marker);
        if (!station.IsLeader)
        {
            UpdateFollowerStyle(station);
            station.ManualEdit += OnDraftChanged;
            marker.BindInput(station, drag, () => StationSelected?.Invoke(station));
        }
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
            StationSelected?.Invoke(station);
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
        StationMarker nextMarker = null;
        if (preview != null)
        {
            markers.TryGetValue(preview, out nextMarker);
        }

        if (nextMarker == activeMarker)
        {
            return;
        }

        drag.Cancel();
        activeMarker = nextMarker;
        if (activeMarker == null)
        {
            highlight.Hide();
            return;
        }

        if (radiusPixels > 0)
        {
            highlight.ShowAt(activeMarker, radiusPixels, canvas);
        }
    }

    internal void FollowHeading(float headingDegrees)
    {
        if (this.headingDegrees != headingDegrees)
        {
            this.headingDegrees = headingDegrees;
            grid.FollowHeading(headingDegrees);
            PositionStations();
        }
    }

    private double FarthestRangeNm => markers.Count == 0
        ? 0 : markers.Values.Max(marker => marker.RangeNm);

    internal void ExpandAfterEdit()
    {
        ChangeScale(scale.ExpandToInclude(FarthestRangeNm));
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs wheel)
    {
        // Consume even at the limits. A captured drag must keep its original projection.
        wheel.Handled = true;
        if (canvas.IsMouseCaptured || markers.Count == 0 || CameraUsesWheel())
        {
            return;
        }

        if (wheel.Delta > 0)
        {
            ZoomIn();
        }
        else if (wheel.Delta < 0)
        {
            ZoomOut();
        }
    }

    private static bool CameraUsesWheel()
    {
        // Optical zoom reads Unity input directly. World displays bypass the UI mouse guard.
        if (!Singleton<CameraManager>.InstanceExists())
        {
            return false;
        }

        var camera = Singleton<CameraManager>.Instance;

        return camera.IsOpticalViewActive || camera.MouseOnWorldDisplay;
    }

    private void ZoomIn()
    {
        var next = snapping.PlanZoomIn(scale, FarthestRangeNm);
        if (next.rangeStepNm != snapping.RangeStepNm)
        {
            snapping.RangeStepNm = next.rangeStepNm;
            snappingControls.RefreshRangeStep();
        }

        ChangeScale(next.scale);
    }

    private void ZoomOut() => ChangeScale(scale.ZoomOut());

    private void ResetZoom()
    {
        scale = PlotScale.Fit(markers.Values.Select(marker => marker.RangeNm));
        UpdateGridLayout();
    }

    private void ChangeScale(PlotScale requested)
    {
        if (requested.RadiusNm != scale.RadiusNm)
        {
            scale = requested;
            UpdateGridLayout();
        }
    }

    private void UpdateZoomControls()
    {
        bool loaded = markers.Count > 0;
        bool canZoomIn = snapping.PlanZoomIn(scale, FarthestRangeNm).scale != scale;
        zoom.SetEnabled(loaded && scale.CanZoomOut, loaded, loaded && canZoomIn);
    }

    internal void OnDraftChanged()
    {
        // A keyboard edit made during capture takes precedence over the pending drop.
        drag.Cancel();
        UpdateZoomControls();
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
            highlight.ShowAt(activeMarker, radiusPixels, canvas);
        }
    }

    private void UpdateGridLayout()
    {
        // Explicit step changes and automatic fitting respect the selected increment.
        scale = scale.WithMinimumRadius(snapping.MinimumPlotRadiusNm);
        UpdateZoomControls();
        grid.SetLayout(scale, snapping, reference, headingDegrees);
        RedrawGrid();
    }

    private void RedrawGrid()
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
