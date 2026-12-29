using System;

namespace ExtendedFormationEditor.Core.Editing;

/// <summary>Local station state shared by the station list, plot and generators.</summary>
internal sealed class EditableStation
{
    private float previewHeadingDegrees;

    internal string DisplayName { get; }
    internal string ShortName { get; }
    internal string ClassName { get; }
    internal bool IsLeader { get; }
    internal bool IsEditable { get; private set; }
    internal CoordinateDraft Coordinates { get; }
    internal StationPreview Preview { get; }
    internal bool HasChanges => Coordinates.HasChanges;

    internal event Action FieldsChanged;
    internal event Action ManualEdit;

    /// <summary>
    /// Original X/Z offsets use world units in the stored frame. Followers remain locked
    /// until the host supplies their eligibility through SetEditable.
    /// </summary>
    internal EditableStation(string displayName, string shortName, string className, bool isLeader,
        (float x, float z) originalPosition, BearingReference storedReference,
        BearingReference selectedReference, float headingDegrees)
    {
        DisplayName = displayName;
        ShortName = shortName;
        ClassName = className;
        IsLeader = isLeader;
        previewHeadingDegrees = headingDegrees;

        double offsetDegrees = Polar.FrameOffsetDegrees(
            storedReference, selectedReference, headingDegrees);
        Coordinates = new CoordinateDraft(
            originalPosition.x, originalPosition.z, offsetDegrees, selectedReference);
        Preview = new StationPreview(Coordinates, storedReference, selectedReference, headingDegrees);
    }

    /// <summary>Report lock transitions without discarding pending changes.</summary>
    internal bool SetEditable(bool editable)
    {
        if (IsLeader || editable == IsEditable)
        {
            return false;
        }

        IsEditable = editable;
        return true;
    }

    internal void UpdateText(string bearing, string range)
    {
        if (!IsEditable || (Coordinates.BearingText == bearing && Coordinates.RangeText == range))
        {
            return;
        }

        // Assigning either field replaces its precise value with the typed text.
        if (Coordinates.BearingText != bearing)
        {
            Coordinates.BearingText = bearing;
        }

        if (Coordinates.RangeText != range)
        {
            Coordinates.RangeText = range;
        }

        FinishManualEdit();
    }

    internal bool TrySetTarget(double bearingDegrees, double rangeNm)
    {
        if (!IsEditable || !Coordinates.TrySetTarget(bearingDegrees, rangeNm))
        {
            return false;
        }

        FinishManualEdit();
        return true;
    }

    private void FinishManualEdit()
    {
        RefreshPreview();
        NotifyFieldsChanged();
        ManualEdit?.Invoke();
    }

    internal void RefreshPreview() => Preview.Refresh(previewHeadingDegrees);

    internal void NotifyFieldsChanged() => FieldsChanged?.Invoke();

    internal void FollowHeading(BearingReference storedReference, float headingDegrees,
        bool editingBearing)
    {
        if (storedReference == Preview.Reference)
        {
            return;
        }

        // Follow the turn on the plot without replacing text under the user's caret.
        if (previewHeadingDegrees != headingDegrees)
        {
            previewHeadingDegrees = headingDegrees;
            Preview.Refresh(headingDegrees);
        }

        if (editingBearing)
        {
            return;
        }

        double offsetDegrees = Polar.FrameOffsetDegrees(
            storedReference, Preview.Reference, headingDegrees);
        string previousBearing = Coordinates.BearingText;
        Coordinates.FollowHeading(offsetDegrees);
        if (Coordinates.BearingText != previousBearing)
        {
            NotifyFieldsChanged();
        }
    }
}
