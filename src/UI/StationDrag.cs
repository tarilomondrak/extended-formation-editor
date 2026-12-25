using System;
using ExtendedFormationEditor.Core;
using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>
/// Captures a marker press on the plot, not on the moving marker. Until release only the
/// marker moves, so losing capture leaves even an incomplete numeric draft untouched.
/// </summary>
internal sealed class StationDrag
{
    private const float DragThresholdPixels = 5;
    private readonly Canvas plot;
    private readonly Canvas overlay;
    private readonly Action redraw;
    private StationRow row;
    private StationMarker marker;
    private Point press;
    private Point start;
    private Point destination;
    private bool dragging;
    private (double bearingDegrees, double rangeNm) target;

    internal StationDrag(Canvas plot, Canvas overlay, Action redraw)
    {
        this.plot = plot;
        this.overlay = overlay;
        this.redraw = redraw;
        plot.PreviewMouseMove += Move;
        plot.PreviewMouseLeftButtonUp += Release;
        plot.LostMouseCapture += (_, _) => Cancel();
    }

    internal void Begin(
        StationRow station, StationMarker selectedMarker, MouseButtonEventArgs click)
    {
        if (row != null || !plot.CaptureMouse())
        {
            return;
        }

        row = station;
        marker = selectedMarker;
        press = click.GetPosition(overlay);
        start = new Point(Canvas.GetLeft(marker.Root), Canvas.GetTop(marker.Root));
    }

    private void Move(object sender, MouseEventArgs mouse)
    {
        if (row == null)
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
    }

    private void UpdatePointer(Point pointer)
    {
        // Preserve the grab offset rather than jumping the marker centre to the cursor.
        Vector delta = pointer - press;
        if (!dragging && delta.Length < DragThresholdPixels)
        {
            return;
        }

        dragging = true;
        destination = new Point(start.X + delta.X, start.Y + delta.Y);
        redraw();
    }

    internal void Preview(PlotProjection projection, float headingDegrees, StationSnapping snapping)
    {
        if (!dragging)
        {
            return;
        }

        BearingReference reference = row.Preview.Reference;
        target = projection.DragTarget(
                    destination.X, destination.Y, reference, headingDegrees, snapping);
        var (x, z) = Polar.Position(target.bearingDegrees, target.rangeNm, 0);
        marker.PositionAt(projection, headingDegrees, x, z);
    }

    private void Release(object sender, MouseButtonEventArgs mouse)
    {
        if (row == null)
        {
            return;
        }

        mouse.Handled = true;
        UpdatePointer(mouse.GetPosition(overlay));
        StationRow selected = row;
        bool moved = dragging && (destination - start).Length > 0;
        EndCapture();
        if (moved)
        {
            selected.FinishDrag(target.bearingDegrees, target.rangeNm);
        }

        // A cancelled or rejected drop must also put the marker back on its draft.
        redraw();
    }

    internal void Cancel()
    {
        if (row != null)
        {
            EndCapture();
            redraw();
        }
    }

    private void EndCapture()
    {
        // ReleaseMouseCapture can synchronously raise LostMouseCapture.
        row = null;
        marker = null;
        dragging = false;
        if (plot.IsMouseCaptured)
        {
            plot.ReleaseMouseCapture();
        }
    }
}
