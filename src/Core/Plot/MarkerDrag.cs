namespace ExtendedFormationEditor.Core.Plot;

/// <summary>Tracks a grab relative to the marker's original centre, in plot pixels.</summary>
internal sealed class MarkerDrag
{
    private const float ThresholdPixels = 5;
    private readonly float startRightPixels;
    private readonly float startDownPixels;
    private readonly BearingReference reference;
    private float rightPixels;
    private float downPixels;

    internal bool IsDragging { get; private set; }
    internal bool HasMoved => IsDragging &&
        (rightPixels != startRightPixels || downPixels != startDownPixels);

    internal MarkerDrag(float startRightPixels, float startDownPixels, BearingReference reference)
    {
        this.startRightPixels = startRightPixels;
        this.startDownPixels = startDownPixels;
        this.reference = reference;
    }

    /// <summary>Use displacement from the press, not the previous pointer event.</summary>
    internal void Update(float deltaRightPixels, float deltaDownPixels)
    {
        // Once the threshold is crossed, follow the pointer even back inside it.
        float distanceSquared =
            deltaRightPixels * deltaRightPixels + deltaDownPixels * deltaDownPixels;
        if (!IsDragging && distanceSquared < ThresholdPixels * ThresholdPixels)
        {
            return;
        }

        IsDragging = true;
        rightPixels = startRightPixels + deltaRightPixels;
        downPixels = startDownPixels + deltaDownPixels;
    }

    internal (double bearingDegrees, double rangeNm) Target(
        PlotProjection projection, float headingDegrees, StationSnapping snapping)
    {
        return projection.DragTarget(rightPixels, downPixels, reference, headingDegrees, snapping);
    }
}
