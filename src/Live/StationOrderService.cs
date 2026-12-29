using System.Collections.Generic;
using ExtendedFormationEditor.Core;
using SeaPower;
using UnityEngine;

namespace ExtendedFormationEditor.Live;

/// <summary>
/// Validates a single Apply against the live formation before replacing any waypoints.
/// Sea Power issues orders sequentially and cannot roll back a partially applied batch.
/// </summary>
internal sealed class StationOrderService
{
    private readonly FormationSnapshot snapshot;
    private readonly BearingReference selectedReference;

    private bool ModeChanged => selectedReference != snapshot.StoredReference;

    internal StationOrderService(FormationSnapshot snapshot, BearingReference selectedReference)
    {
        this.snapshot = snapshot;
        this.selectedReference = selectedReference;
    }

    internal bool TryApply(UnitFormation menuFormation, IReadOnlyList<LiveStation> stations,
        out int stationCount, out string error)
    {
        stationCount = 0;
        if (!FormationSnapshot.CanOpen(menuFormation) || menuFormation != snapshot.Formation ||
            !snapshot.IsCurrent())
        {
            error = "Formation changed. Click Revert to reload it.";
            return false;
        }

        // A mode change affects every station, including vacant slots absent from the session.
        if (ModeChanged && stations.Count != menuFormation.Stations.Count)
        {
            error = "Vacant or changed stations block switching. Click Revert to reload.";
            return false;
        }

        var orders = new List<StationOrder>();
        if (!TryPrepareOrders(stations, orders, out error))
        {
            return false;
        }

        IssueOrders(orders);
        stationCount = orders.Count;

        return true;
    }

    private bool TryPrepareOrders(
        IReadOnlyList<LiveStation> stations, List<StationOrder> orders, out string error)
    {
        // Sample heading once so all followers use the same frame during a turn.
        double offsetDegrees = Polar.FrameOffsetDegrees(
            snapshot.StoredReference, selectedReference, snapshot.HeadingDegrees);

        foreach (LiveStation station in stations)
        {
            if (station.Editing.IsLeader || (!ModeChanged && !station.Editing.HasChanges))
            {
                continue;
            }

            if (!TryValidateEdit(station, offsetDegrees, out Vector3 target, out error))
            {
                return false;
            }

            // Unity's comparison ignores tiny rounding differences. A mode change still
            // needs a new waypoint even when the station vector happens to be identical.
            if (ModeChanged || target != station.OriginalPosition)
            {
                orders.Add(new StationOrder(station.Station, target));
            }
        }

        error = null;
        return true;
    }

    private bool TryValidateEdit(LiveStation station, double offsetDegrees,
        out Vector3 target, out string error)
    {
        target = default;
        if (!station.Editing.IsEditable && station.Editing.HasChanges)
        {
            error = "An edited station is locked. Wait for it to unlock or Revert all edits.";
            return false;
        }

        if (!station.CanStillEdit(snapshot))
        {
            error = ModeChanged
                ? "Locked or changed followers block switching. Click Revert and check orders."
                : "An edited ship or its station changed. Click Revert to reload.";
            return false;
        }

        if (!station.Editing.Coordinates.TryGetTarget(offsetDegrees, out var position))
        {
            error = $"{station.Ship.DisplayNameShort}: enter ±{Polar.MaximumBearingDegrees} " +
                $"degrees and >0 to {Polar.MaximumRangeNm} NM.";
            return false;
        }

        target = new Vector3(position.x, station.OriginalPosition.y, position.z);
        error = null;

        return true;
    }

    private void IssueOrders(IReadOnlyList<StationOrder> orders)
    {
        // Each new relative waypoint captures the formation flag at creation time.
        UnitFormation formation = snapshot.Formation;
        if (ModeChanged)
        {
            formation.RotateStationsAroundLeader =
                selectedReference == BearingReference.RelativeToBow;
        }

        foreach (StationOrder order in orders)
        {
            formation.ChangeStationPosition(order.Station, order.Position, setStationHeight: false);
        }
    }
}
