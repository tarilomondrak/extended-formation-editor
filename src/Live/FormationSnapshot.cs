using ExtendedFormationEditor.Core;
using SeaPower;
using SeaPower.RollingReplay;

namespace ExtendedFormationEditor.Live;

/// <summary>
/// Captures the formation, leader and storage frame when the editor loads.
/// The ship's heading stays live; a leader replacement invalidates the snapshot.
/// </summary>
internal sealed class FormationSnapshot
{
    private readonly ObjectBase flagship;

    internal UnitFormation Formation { get; }
    internal Station Leader { get; }
    internal BearingReference StoredReference { get; }

    internal float HeadingDegrees => flagship.Heading.Value;

    internal FormationSnapshot(UnitFormation formation)
    {
        Formation = formation;
        Leader = formation.LeaderStation;
        flagship = Leader.UnitObject;
        StoredReference = formation.RotateStationsAroundLeader
            ? BearingReference.RelativeToBow
            : BearingReference.GridNorth;
    }

    internal static bool CanOpen(UnitFormation formation)
    {
        if (RollingReplayManager.IsActive || formation == null || formation._isDisbanded)
        {
            return false;
        }

        ObjectBase leader = formation.LeaderStation?.UnitObject;

        return CanCommand(leader) && leader.Formation == formation;
    }

    internal static bool CanCommand(ObjectBase ship)
    {
        // Unity's null comparison also catches destroyed native objects.
        return ship != null && ship is Vessel && !ship.IsDestroyed && ship.AcceptsOrdersFromPlayer;
    }

    internal bool IsCurrent()
    {
        bool rotatesWithLeader = StoredReference == BearingReference.RelativeToBow;

        return flagship != null && !flagship.IsDestroyed &&
            !Formation._isDisbanded &&
            Formation.LeaderStation == Leader &&
            Leader.UnitObject == flagship &&
            Formation.RotateStationsAroundLeader == rotatesWithLeader;
    }

    internal bool CanEdit(Station station)
    {
        ObjectBase ship = station.UnitObject;
        if (station == Leader || station.Disabled || !CanCommand(ship))
        {
            return false;
        }

        // Both station and ship track independence. Replacing a waypoint in either
        // state could interrupt a separate order. Special frames and heights are locked.
        return !station.UnitActsIndependently.Value &&
            !ship.ActsIndependentlyInFormation.Value &&
            !station.rotationOverride.enabled &&
            ship.Formation?.SetHeight == false;
    }
}
