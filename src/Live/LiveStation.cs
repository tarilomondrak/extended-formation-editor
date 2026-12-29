using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using SeaPower;
using Vector3 = UnityEngine.Vector3;

namespace ExtendedFormationEditor.Live;

/// <summary>Links a local draft to the original live station and its occupant.</summary>
internal sealed class LiveStation
{
    private readonly FormationSnapshot snapshot;

    internal Station Station { get; }
    internal ObjectBase Ship { get; }
    internal Vector3 OriginalPosition { get; }
    internal EditableStation Editing { get; }

    internal LiveStation(Station station, FormationSnapshot snapshot,
        BearingReference selectedReference, float headingDegrees)
    {
        this.snapshot = snapshot;
        Station = station;
        Ship = station.UnitObject;
        OriginalPosition = station.StationPosition;

        // The full vessel name includes the pennant number (e.g. Cardiff D108).
        string shortName = Ship.DisplayNameShort;
        string fullName = Ship is Vessel ? Ship.DisplayNameFull : null;
        string displayName = string.IsNullOrWhiteSpace(fullName) ? shortName : fullName;
        string className = Ship is Vessel ? Ship.ClassNameShort : null;

        Editing = new EditableStation(displayName, shortName, className, station == snapshot.Leader,
            (OriginalPosition.x, OriginalPosition.z), StoredReference(), selectedReference,
            headingDegrees);
        Editing.SetEditable(snapshot.CanEdit(station));
    }

    private BearingReference StoredReference()
    {
        // Sea Power can override the formation's rotation for an individual station.
        var rotation = Station.rotationOverride;
        if (!rotation.enabled)
        {
            return snapshot.StoredReference;
        }

        return rotation.rotates ? BearingReference.RelativeToBow : BearingReference.GridNorth;
    }

    internal void FollowHeading(float headingDegrees, bool editingBearing)
    {
        if (!Editing.IsLeader && Ship != null && Station.UnitObject == Ship)
        {
            Editing.FollowHeading(StoredReference(), headingDegrees, editingBearing);
        }
    }

    internal bool RefreshEditability() => Editing.SetEditable(!Editing.IsLeader && CanEditNow());

    internal bool CanStillEdit(FormationSnapshot currentSnapshot)
    {
        return snapshot == currentSnapshot && Editing.IsEditable && CanEditNow();
    }

    private bool CanEditNow()
    {
        UnitFormation formation = snapshot.Formation;

        // Exact equality detects external edits, even ones too small to display.
        return formation.Stations.Contains(Station) &&
            Ship != null &&
            Station.UnitObject == Ship &&
            Ship.Formation == formation &&
            snapshot.CanEdit(Station) &&
            OriginalPosition.Equals(Station.StationPosition);
    }
}
