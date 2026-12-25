namespace ExtendedFormationEditor.Core;

/// <summary>
/// Pending input for a station. Keep the assigned X/Z vector in Unity units separate
/// from the rounded text so changing one field preserves the other's full precision.
/// </summary>
internal sealed class StationDraft
{
    private readonly float originalX;
    private readonly float originalZ;
    private string initialBearing;
    private readonly string initialRange;

    private double? draggedBearingDegrees;
    private double? draggedRangeNm;
    private string bearingText;
    private string rangeText;

    // Editing one numeric field must not round away the other dragged coordinate.
    internal string BearingText
    {
        get => bearingText;
        set
        {
            bearingText = value;
            draggedBearingDegrees = null;
        }
    }

    internal string RangeText
    {
        get => rangeText;
        set
        {
            rangeText = value;
            draggedRangeNm = null;
        }
    }

    private bool BearingChanged => draggedBearingDegrees.HasValue ||
        (BearingText != initialBearing && !MatchesDisplayedBearing());
    private bool RangeChanged => draggedRangeNm.HasValue ||
        (RangeText != initialRange && !MatchesDisplayedRange());
    internal bool HasChanges => BearingChanged || RangeChanged;

    internal StationDraft(float originalX, float originalZ, double frameOffsetDegrees)
    {
        this.originalX = originalX;
        this.originalZ = originalZ;
        initialBearing = DisplayBearing(frameOffsetDegrees);
        initialRange = Polar.FormatRange(Polar.RangeNm(originalX, originalZ));
        BearingText = initialBearing;
        RangeText = initialRange;
    }

    /// <summary>Accept both preview coordinates together, never a partial drag.</summary>
    internal bool TrySetDragTarget(double bearingDegrees, double rangeNm)
    {
        if (double.IsNaN(rangeNm) || rangeNm <= 0 || rangeNm > Polar.MaximumRangeNm ||
            double.IsNaN(bearingDegrees) || double.IsInfinity(bearingDegrees))
        {
            return false;
        }

        bearingText = Polar.FormatBearing(bearingDegrees);
        rangeText = Polar.FormatRange(rangeNm);
        draggedBearingDegrees = Polar.Wrap(bearingDegrees);
        draggedRangeNm = rangeNm;

        return true;
    }

    private bool MatchesDisplayedBearing()
    {
        if (!Polar.TryParseBearing(BearingText, out double degrees))
        {
            return false;
        }

        return Polar.TryParseBearing(initialBearing, out double displayed) && degrees == displayed;
    }

    private bool MatchesDisplayedRange()
    {
        // 0.0 can be a rounded display value, even though it is not a valid new range.
        return Polar.TryParseDecimal(RangeText, out double rangeNm) &&
            Polar.TryParseDecimal(initialRange, out double displayed) && rangeNm == displayed;
    }

    private string DisplayBearing(double frameOffsetDegrees)
    {
        double degrees = Polar.BearingDegrees(originalX, originalZ, frameOffsetDegrees);

        return Polar.FormatBearing(degrees);
    }

    internal void FollowHeading(double frameOffsetDegrees)
    {
        if (BearingChanged)
        {
            return;
        }

        // A leader turn updates both the display and its baseline, not the pending order.
        initialBearing = DisplayBearing(frameOffsetDegrees);
        BearingText = initialBearing;
    }

    /// <summary>Resolves the draft using the frame offset at Apply, not at load.</summary>
    internal bool TryGetTarget(double frameOffsetDegrees, out (float x, float z) target)
    {
        target = (originalX, originalZ);
        bool editBearing = BearingChanged;
        bool editRange = RangeChanged;
        double bearingDegrees = draggedBearingDegrees ?? 0;
        double rangeNm = draggedRangeNm ?? 0;

        // A short positive range may display as 0.0. Validate only the edited fields.
        if (editBearing && !draggedBearingDegrees.HasValue &&
            !Polar.TryParseBearing(BearingText, out bearingDegrees))
        {
            return false;
        }

        if (editRange && !draggedRangeNm.HasValue && !Polar.TryParseRange(RangeText, out rangeNm))
        {
            return false;
        }

        if (editBearing && !editRange && !CanKeepOriginalRange())
        {
            return false;
        }

        target = Polar.CalculateEditedPosition(originalX, originalZ, frameOffsetDegrees,
            editBearing ? bearingDegrees : null, editRange ? rangeNm : null);

        return true;
    }

    private bool CanKeepOriginalRange()
    {
        double rangeNm = Polar.RangeNm(originalX, originalZ);

        double storedLimitNm = Polar.MaximumRangeNm * (1 + Polar.StoredRangeRelativeError);

        return rangeNm > 0 && rangeNm <= storedLimitNm;
    }
}
