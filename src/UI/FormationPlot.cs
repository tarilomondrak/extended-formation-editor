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
    private const int SpokeStepDegrees = 30;
    private const float LabelWidth = 62;
    private const float LabelHeight = 20;
    private const float LabelGap = 3;

    private readonly Ellipse[] rings = new Ellipse[PlotScale.RingCount];
    private readonly Line[] diameters = new Line[180 / SpokeStepDegrees];
    private readonly TextBlock north = CreateLabel();
    private readonly TextBlock east = CreateLabel();
    private readonly TextBlock south = CreateLabel();
    private readonly TextBlock west = CreateLabel();
    private readonly Canvas overlay = new();
    private readonly Dictionary<StationPreview, StationMarker> markers = new();
    private readonly StationHighlight highlight = new();
    private readonly StationDrag drag;
    private StationMarker activeMarker;
    private readonly Brush highlightBrush;
    private readonly Brush followerBrush;
    private readonly Brush lockedBrush;
    private readonly HeadingArrow arrow;
    private PlotScale scale = PlotScale.Default;
    private float headingDegrees;
    private float radius;

    private readonly StationSnapping snapping;
        private readonly Canvas canvas = new()
    {
        Margin = new Thickness(EditorStyle.PanelInset),
        ClipToBounds = true,
        Focusable = true,
        Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0))
    };

    internal Grid Root { get; } = new();

    internal FormationPlot(MainGameView host, StationSnapping snapping)
    {
        this.snapping = snapping;
        AddPlotLayout(host.TryFindResource("Brush.Border.Normal") as Brush);
        InitializeCanvas(host);

        highlightBrush = host.TryFindResource("Brush.Foreground.Highlight") as Brush;
        followerBrush = host.TryFindResource("Brush.Button.BackgroundOver") as Brush;
        lockedBrush = host.TryFindResource("Brush.Foreground.Normal") as Brush;
        arrow = new HeadingArrow(highlightBrush);
        canvas.Children.Add(overlay);
        highlight.BearingLine.IsHitTestVisible = false;
        highlight.Marker.IsHitTestVisible = false;
        drag = new StationDrag(canvas, overlay, PositionStations);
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
        Root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Root.Children.Add(canvas);
        Grid.SetRow(controls.Root, 1);
        Root.Children.Add(controls.Root);
    }

    private void InitializeCanvas(MainGameView host)
    {
        // Match the native FormationView bullseye without binding its live station controls.
        AddGrid(host.TryFindResource("Brush.TextBox.Foreground") as Brush);
        canvas.Children.Add(north);
        canvas.Children.Add(east);
        canvas.Children.Add(south);
        canvas.Children.Add(west);
        SetScale(PlotScale.Default);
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

    internal void ShowAssignments(
        IEnumerable<StationRow> rows, FormationSnapshot snapshot, float headingDegrees)
    {
        this.headingDegrees = headingDegrees;
        overlay.Children.Add(arrow.Root);
        overlay.Children.Add(highlight.BearingLine);
        foreach (StationRow row in rows)
        {
            AddMarker(row, snapshot);
        }

        overlay.Children.Add(highlight.Marker);
        SetScale(PlotScale.Fit(markers.Values.Select(marker => marker.RangeNm)));
        PositionStations();
    }

    private void AddMarker(StationRow row, FormationSnapshot snapshot)
    {
        bool isLeader = row.Station == snapshot.Leader;
        var marker = new StationMarker(
            row.Ship.DisplayNameShort, highlightBrush, isLeader, row.Preview);
        markers.Add(row.Preview, marker);
        if (!isLeader)
        {
            UpdateFollowerStyle(row);
        }

        marker.BindInput(row, drag);
        overlay.Children.Add(marker.Root);
    }

    internal void UpdateFollowerStyle(StationRow row)
    {
        StationMarker marker = markers[row.Preview];
        marker.StyleFollower(row.IsEditable ? followerBrush : lockedBrush, row.IsEditable);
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

        if (radius > 0)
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
        string range = Polar.FormatRange(scale.RadiusNm) + " NM";
        north.Text = range;
        east.Text = range;
        south.Text = range;
        west.Text = range;
    }

    internal void OnDraftChanged()
    {
        // A keyboard edit made during capture takes precedence over the pending drop.
        drag.Cancel();
        PositionStations();
    }

    private void PositionStations()
    {
        if (radius <= 0 || markers.Count == 0)
        {
            return;
        }

        arrow.PointTo(headingDegrees, radius);
        var projection = new PlotProjection(scale, radius);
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

    private void AddGrid(Brush stroke)
    {
        for (int index = 0; index < rings.Length; index++)
        {
            rings[index] = new Ellipse { Stroke = stroke, StrokeThickness = 1, Opacity = 0.25f };
            canvas.Children.Add(rings[index]);
        }

        // Each diameter supplies two opposite spokes.
        for (int index = 0; index < diameters.Length; index++)
        {
            diameters[index] = new Line { Stroke = stroke, StrokeThickness = 1, Opacity = 0.25f };
            canvas.Children.Add(diameters[index]);
        }
    }

    private static TextBlock CreateLabel() => new()
    {
        TextAlignment = TextAlignment.Center,
        Width = LabelWidth,
        Height = LabelHeight
    };

    private void Resize()
    {
        float centreX = canvas.ActualWidth / 2;
        float centreY = canvas.ActualHeight / 2;
        // Reserve label space on both axes before fitting a circle into the remaining area.
        radius = Math.Min(centreX - LabelWidth, centreY - LabelHeight) - LabelGap;
        if (radius <= 0)
        {
            return;
        }

        ResizeRings(centreX, centreY, radius);
        ResizeSpokes(centreX, centreY, radius);
        PositionLabels(centreX, centreY, radius + LabelGap);

        // The overlay uses the leader as its origin, just like PlotProjection.
        Canvas.SetLeft(overlay, centreX);
        Canvas.SetTop(overlay, centreY);
        PositionStations();
    }

    private void ResizeRings(float centreX, float centreY, float radius)
    {
        for (int index = 0; index < rings.Length; index++)
        {
            float ringRadius = radius * (index + 1) / rings.Length;
            Ellipse ring = rings[index];
            ring.Width = 2 * ringRadius;
            ring.Height = 2 * ringRadius;
            Canvas.SetLeft(ring, centreX - ringRadius);
            Canvas.SetTop(ring, centreY - ringRadius);
        }
    }

    private void ResizeSpokes(float centreX, float centreY, float radius)
    {
        for (int index = 0; index < diameters.Length; index++)
        {
            double radians = index * SpokeStepDegrees * Math.PI / 180;
            float right = radius * (float)Math.Sin(radians);
            float up = radius * (float)Math.Cos(radians);
            Line diameter = diameters[index];
            diameter.X1 = centreX + right;
            diameter.Y1 = centreY - up;
            diameter.X2 = centreX - right;
            diameter.Y2 = centreY + up;
        }
    }

    private void PositionLabels(float centreX, float centreY, float offset)
    {
        Canvas.SetLeft(north, centreX - LabelWidth / 2);
        Canvas.SetTop(north, centreY - offset - LabelHeight);
        Canvas.SetLeft(south, centreX - LabelWidth / 2);
        Canvas.SetTop(south, centreY + offset);
        Canvas.SetLeft(west, centreX - offset - LabelWidth);
        Canvas.SetTop(west, centreY - LabelHeight / 2);
        Canvas.SetLeft(east, centreX + offset);
        Canvas.SetTop(east, centreY - LabelHeight / 2);
    }
}
