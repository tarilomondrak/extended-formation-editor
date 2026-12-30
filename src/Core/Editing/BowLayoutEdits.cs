using System;
using System.Collections.Generic;
using System.Linq;

namespace ExtendedFormationEditor.Core.Editing;

/// <summary>One roster entry's precise bow target and corresponding plot position.</summary>
internal readonly struct BowStationChange
{
    internal int Index { get; }
    internal (float x, float z) Position { get; }
    internal (double bearingDegrees, double rangeNm) Coordinates { get; }
    internal (float starboardNm, float aheadNm) OffsetNm =>
        Polar.BowOffsetNm(Coordinates.bearingDegrees, Coordinates.rangeNm);

    internal BowStationChange(int index, (float x, float z) position,
        (double bearingDegrees, double rangeNm) coordinates)
    {
        Index = index;
        Position = position;
        Coordinates = coordinates;
    }
}

/// <summary>Completed bow-relative edits, independent of the current typing preview.</summary>
internal sealed class BowLayoutEdits
{
    private readonly IReadOnlyList<EditableStation> stations;
    private readonly (float x, float z)[] baseline;
    private List<BowStationChange> pending;
    private bool submitting;

    internal bool HasPending => pending != null;

    internal BowLayoutEdits(IReadOnlyList<EditableStation> stations)
    {
        this.stations = stations;
        baseline = stations.Select(station => station.Preview.Position).ToArray();
    }

    internal void Cancel() => pending = null;

    /// <summary>Freeze a whole valid layout, never the plot's last-valid fallback.</summary>
    internal string Complete()
    {
        if (submitting)
        {
            return null;
        }

        pending = null;
        var changes = new List<BowStationChange>();
        for (int index = 1; index < stations.Count; index++)
        {
            var station = stations[index];
            // Stored and displayed bearings share the bow frame, regardless of planned heading.
            if (!station.IsEditable ||
                !station.Coordinates.TryGetTarget(0, out var target, out var coordinates))
            {
                return $"{station.DisplayName}: check the bearing and range.";
            }

            if (!SamePosition(target, baseline[index]))
            {
                changes.Add(new BowStationChange(index, target, coordinates));
            }
        }

        pending = changes.Count > 0 ? changes : null;
        return null;
    }

    private static bool SamePosition((float x, float z) target, (float x, float z) original)
    {
        // Reprojecting an equivalent bearing (e.g. 360°) can leave a tiny nonzero axis.
        // Compare at stored float precision, not the much coarser UI or save-file rounding.
        double distance = Polar.RangeNm(target.x - original.x, target.z - original.z);
        double range = Polar.RangeNm(original.x, original.z);

        return distance <= range * Polar.StoredRangeRelativeError;
    }

    /// <summary>Consume once, even if native notification fails or re-enters.</summary>
    internal void Submit(Action<IReadOnlyList<BowStationChange>> write)
    {
        if (pending == null || submitting)
        {
            return;
        }

        var completed = pending;
        pending = null;
        submitting = true;
        try
        {
            write(completed);
            foreach (var change in completed)
            {
                baseline[change.Index] = change.Position;
                stations[change.Index].Coordinates.AcceptBowTarget(change);
            }
        }
        finally
        {
            submitting = false;
        }
    }
}
