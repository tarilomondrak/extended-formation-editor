using System.Collections.Generic;

namespace ExtendedFormationEditor.Core.Editing;

/// <summary>
/// Pending input for a station. Keep the assigned X/Z vector in Unity units separate
/// from the rounded text so changing one field preserves the other's full precision.
/// </summary>
internal sealed class CoordinateDraft
{
    private float originalX;
    private float originalZ;
    private readonly BearingReference reference;
    private string initialBearing;
    private string initialRange;

    private (double bearingDegrees, double rangeNm)? acceptedBowCoordinates;
    private double? preciseBearingDegrees;
    private double? preciseRangeNm;
    private string bearingText;
    private string rangeText;

    // Editing one numeric field must not round away the other coordinate.
    internal string BearingText
    {
        get => bearingText;
        set
        {
            bearingText = value;
            preciseBearingDegrees = null;
        }
    }

    internal string RangeText
    {
        get => rangeText;
        set
        {
            rangeText = value;
            preciseRangeNm = null;
        }
    }

    private bool BearingChanged => preciseBearingDegrees.HasValue ||
        (BearingText != initialBearing && !MatchesDisplayedBearing());
    private bool RangeChanged => preciseRangeNm.HasValue ||
        (RangeText != initialRange && !MatchesDisplayedRange());
    internal bool HasChanges => BearingChanged || RangeChanged;

    internal CoordinateDraft(float originalX, float originalZ, double frameOffsetDegrees,
        BearingReference reference = BearingReference.GridNorth)
    {
        this.reference = reference;
        this.originalX = originalX;
        this.originalZ = originalZ;
        initialBearing = DisplayBearing(frameOffsetDegrees);
        initialRange = Polar.FormatRange(Polar.RangeNm(originalX, originalZ));
        BearingText = initialBearing;
        RangeText = initialRange;
    }

    /// <summary>Rebase a completed campaign edit without replacing text under the caret.</summary>
    internal void AcceptBowTarget(BowStationChange change)
    {
        // A subsequent edit can already be in progress when the queued batch is acknowledged.
        if (!TryGetTarget(0, out var current) || current != change.Position)
        {
            return;
        }

        acceptedBowCoordinates = change.Coordinates;
        (originalX, originalZ) = change.Position;
        initialBearing = bearingText;
        initialRange = rangeText;
        preciseBearingDegrees = null;
        preciseRangeNm = null;
    }

    /// <summary>Set both coordinates at full precision or leave the draft unchanged.</summary>
    internal bool TrySetTarget(double bearingDegrees, double rangeNm)
    {
        var position = new FormationPosition(bearingDegrees, rangeNm);
        if (!position.IsValid)
        {
            return false;
        }

        SetTarget(position);

        return true;
    }

    /// <summary>Set targets in draft order only if the entire nonempty batch is valid.</summary>
    internal static bool TrySetTargets(IReadOnlyList<CoordinateDraft> drafts,
        IReadOnlyList<FormationPosition> positions)
    {
        if (drafts.Count == 0 || drafts.Count != positions.Count)
        {
            return false;
        }

        foreach (FormationPosition position in positions)
        {
            if (!position.IsValid)
            {
                return false;
            }
        }

        for (int index = 0; index < drafts.Count; index++)
        {
            drafts[index].SetTarget(positions[index]);
        }

        return true;
    }

    private void SetTarget(FormationPosition position)
    {
        bearingText = Polar.FormatBearing(position.BearingDegrees, reference);
        rangeText = Polar.FormatRange(position.RangeNm);
        preciseBearingDegrees = Polar.Wrap(position.BearingDegrees);
        preciseRangeNm = position.RangeNm;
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
        // A tiny positive range can display as 0.00, even though zero is invalid input.
        return Polar.TryParseDecimal(RangeText, out double rangeNm) &&
            Polar.TryParseDecimal(initialRange, out double displayed) && rangeNm == displayed;
    }

    private string DisplayBearing(double frameOffsetDegrees)
    {
        double degrees = Polar.BearingDegrees(originalX, originalZ, frameOffsetDegrees);

        return Polar.FormatBearing(degrees, reference);
    }

    internal void FinishBearingEdit()
    {
        if (reference != BearingReference.RelativeToBow || preciseBearingDegrees.HasValue ||
            !Polar.TryParseBearing(BearingText, out double degrees))
        {
            return;
        }

        string formatted = Polar.FormatBowInput(BearingText);
        if (formatted == BearingText)
        {
            return;
        }

        // Reformatting must neither create an order nor alter a pending target.
        if (BearingChanged)
        {
            preciseBearingDegrees = degrees;
        }

        bearingText = formatted;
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

    /// <summary>Uses the frame offset at preview or Apply time, not at load.</summary>
    internal bool TryGetTarget(double frameOffsetDegrees, out (float x, float z) target)
    {
        return TryGetTarget(frameOffsetDegrees, out target, out _);
    }

    /// <summary>Keep the readout in the selected frame before rounding to Unity floats.</summary>
    internal bool TryGetTarget(double frameOffsetDegrees, out (float x, float z) target,
        out (double bearingDegrees, double rangeNm) coordinates)
    {
        target = (originalX, originalZ);
        coordinates = default;

        // A null coordinate keeps the original precision, even if its display rounded to zero.
        if (!TryResolveBearing(out double? bearingDegrees) || !TryResolveRange(out double? rangeNm))
        {
            return false;
        }

        if (bearingDegrees.HasValue && !rangeNm.HasValue && !CanKeepOriginalRange())
        {
            return false;
        }

        // A subsequent single-field edit must retain the other submitted coordinate,
        // not a value reconstructed from the rounded label or the plot's float vector.
        if (acceptedBowCoordinates.HasValue)
        {
            bearingDegrees ??= acceptedBowCoordinates.Value.bearingDegrees;
            rangeNm ??= acceptedBowCoordinates.Value.rangeNm;
        }

        target = Polar.CalculateEditedPosition(
            originalX, originalZ, frameOffsetDegrees, bearingDegrees, rangeNm, out coordinates);

        return true;
    }

    private bool TryResolveBearing(out double? bearingDegrees)
    {
        bearingDegrees = preciseBearingDegrees;
        if (bearingDegrees.HasValue || !BearingChanged)
        {
            return true;
        }

        if (!Polar.TryParseBearing(BearingText, out double typedDegrees))
        {
            return false;
        }

        bearingDegrees = typedDegrees;
        return true;
    }

    private bool TryResolveRange(out double? rangeNm)
    {
        rangeNm = preciseRangeNm;
        if (rangeNm.HasValue || !RangeChanged)
        {
            return true;
        }

        if (!Polar.TryParseRange(RangeText, out double typedRangeNm))
        {
            return false;
        }

        rangeNm = typedRangeNm;
        return true;
    }

    private bool CanKeepOriginalRange()
    {
        double rangeNm = Polar.RangeNm(originalX, originalZ);
        double storedLimitNm = Polar.MaximumRangeNm * (1 + Polar.StoredRangeRelativeError);

        return rangeNm > 0 && rangeNm <= storedLimitNm;
    }
}
