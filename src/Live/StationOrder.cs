using SeaPower;
using UnityEngine;

namespace ExtendedFormationEditor.Live;

/// <summary>A validated station offset in Unity units in the selected storage frame.</summary>
internal readonly struct StationOrder
{
    internal Station Station { get; }
    internal Vector3 Position { get; }

    internal StationOrder(Station station, Vector3 position)
    {
        Station = station;
        Position = position;
    }
}
