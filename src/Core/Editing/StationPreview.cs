namespace ExtendedFormationEditor.Core.Editing;

/// <summary>
/// Last valid plot position in the proposed station-keeping frame. Apply always validates
/// the draft again rather than issuing an order from this display-only fallback.
/// </summary>
internal sealed class StationPreview
{
    private readonly CoordinateDraft draft;
    private readonly BearingReference storedReference;

    internal BearingReference Reference { get; }
    internal (float x, float z) Position { get; private set; }
    internal (double bearingDegrees, double rangeNm) Coordinates { get; private set; }
    internal double RangeNm => Polar.RangeNm(Position.x, Position.z);

    internal StationPreview(CoordinateDraft draft, BearingReference storedReference,
        BearingReference selectedReference, double headingDegrees)
    {
        this.draft = draft;
        this.storedReference = storedReference;
        Reference = selectedReference;
        Refresh(headingDegrees);
    }

    internal void Refresh(double headingDegrees)
    {
        // Recompute the frame conversion during a turn, just as Apply would at this heading.
        double offsetDegrees = Polar.FrameOffsetDegrees(storedReference, Reference, headingDegrees);
        if (draft.TryGetTarget(offsetDegrees, out var target, out var coordinates))
        {
            Position = target;
            Coordinates = coordinates;
        }
    }
}
