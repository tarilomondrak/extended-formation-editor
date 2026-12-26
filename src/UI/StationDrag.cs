using System;
using ExtendedFormationEditor.Core;
using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>Captures on the plot so moving the marker cannot interrupt a drag.</summary>
internal sealed class StationDrag
{
    private readonly Canvas plot;
    private readonly Canvas overlay;
    private readonly Action redraw;
    private readonly Action<EditableStation, MarkerDrag> drop;
    private EditableStation capturedStation;
    private StationMarker capturedMarker;
    private Point pointerAtPress;
    private MarkerDrag movement;

    internal StationDrag(Canvas plot, Canvas overlay, Action redraw,
        Action<EditableStation, MarkerDrag> drop)
    {
        this.plot = plot;
        this.overlay = overlay;
        this.redraw = redraw;
        this.drop = drop;
        plot.PreviewMouseMove += Move;
        plot.PreviewMouseLeftButtonUp += Release;
        plot.LostMouseCapture += (_, _) => Cancel();
    }

    internal void Begin(EditableStation station, StationMarker marker, MouseButtonEventArgs click)
    {
        if (capturedStation != null || !plot.CaptureMouse())
        {
            return;
        }

        capturedStation = station;
        capturedMarker = marker;
        pointerAtPress = click.GetPosition(overlay);
        movement = new MarkerDrag(Canvas.GetLeft(marker.Root), Canvas.GetTop(marker.Root),
            station.Preview.Reference);
    }

    private void Move(object sender, MouseEventArgs mouse)
    {
        if (capturedStation == null)
        {
            return;
        }

        mouse.Handled = true;
        if (mouse.LeftButton != MouseButtonState.Pressed)
        {
            Cancel();
            return;
        }

        UpdatePointer(mouse.GetPosition(overlay));
        if (movement.IsDragging)
        {
            redraw();
        }
    }

    private void UpdatePointer(Point pointer)
    {
        Vector delta = pointer - pointerAtPress;
        movement.Update(delta.X, delta.Y);
    }

    internal void Preview(PlotProjection projection, float headingDegrees, StationSnapping snapping)
    {
        if (movement == null || !movement.IsDragging)
        {
            return;
        }

        var target = movement.Target(projection, headingDegrees, snapping);
        // The target is already in the selected frame. PositionAt projects it to grid north.
        var (x, z) = Polar.Position(target.bearingDegrees, target.rangeNm, frameOffsetDegrees: 0);
        capturedMarker.PositionAt(projection, headingDegrees, x, z);
    }

    private void Release(object sender, MouseButtonEventArgs mouse)
    {
        if (capturedStation == null)
        {
            return;
        }

        // The last pointer position may never have produced a move event or a redraw.
        mouse.Handled = true;
        UpdatePointer(mouse.GetPosition(overlay));
        EditableStation station = capturedStation;
        MarkerDrag completed = movement;
        EndCapture();

        if (completed.HasMoved)
        {
            drop(station, completed);
        }

        // A cancelled or rejected drop must also put the marker back on its draft.
        redraw();
    }

    internal void Cancel()
    {
        if (capturedStation != null)
        {
            EndCapture();
            redraw();
        }
    }

    private void EndCapture()
    {
        // ReleaseMouseCapture can synchronously raise LostMouseCapture.
        capturedStation = null;
        capturedMarker = null;
        movement = null;
        if (plot.IsMouseCaptured)
        {
            plot.ReleaseMouseCapture();
        }
    }
}
