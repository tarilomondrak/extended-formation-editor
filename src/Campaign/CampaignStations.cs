using System;
using System.Collections.Generic;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using SeaPower;
using SeapowerUI.ViewModels;

namespace ExtendedFormationEditor.Campaign;

/// <summary>Read the native deployment group's temporary units in roster order.</summary>
internal static class CampaignStations
{
    internal static IReadOnlyList<EditableStation> Capture(
        LinearCampaignTaskForceFormationViewModel model)
    {
        var units = model.GroupOfUnits?.Units;
        if (units == null || units.Count == 0 || units.Count != model.FormationStations.Count ||
            !float.IsFinite(model.Heading.Value))
        {
            throw new InvalidOperationException("Incomplete campaign formation.");
        }

        var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stations = new List<EditableStation>();
        for (int index = 0; index < units.Count; index++)
        {
            var unit = units[index];
            if (string.IsNullOrWhiteSpace(unit?.LinearCampaignTag) ||
                !identities.Add(unit.LinearCampaignTag) ||
                model.FormationStations[index].Unit != unit)
            {
                throw new InvalidOperationException("Ambiguous campaign station identity.");
            }

            stations.Add(CaptureStation(units[0], unit, model.Heading.Value));
        }

        return stations;
    }

    private static EditableStation CaptureStation(Unit leader, Unit unit, float headingDegrees)
    {
        // Match Sea Power's save calculation. StationOffset already subtracts the heading
        // and returns starboard/ahead nautical miles, not Unity world coordinates.
        var offset = Utils.StationOffset(
            leader.UnitGeoPosition, unit.UnitGeoPosition, headingDegrees);
        var position = Polar.FromNauticalMiles(offset.x, offset.y);
        if (!float.IsFinite(position.x) || !float.IsFinite(position.z))
        {
            throw new InvalidOperationException("Invalid campaign station position.");
        }

        var (shortName, className) = ResolveShipLabels(unit);
        const BearingReference reference = BearingReference.RelativeToBow;

        return new EditableStation(unit.VariantAndName.UnitName, shortName, className,
            unit == leader, position, reference, reference, headingDegrees);
    }

    private static (string shortName, string className) ResolveShipLabels(Unit unit)
    {
        // Campaign units store the ship type (e.g. DDG) in ShortName. Use the same
        // vessel variant keys as the native mission editor to find the ship's name.
        var variant = unit.VariantAndName;
        string key = variant.VariantId > 0 ? $"Variant{variant.VariantId}" : "Default";
        var parameters = unit.SOP;
        var variants = parameters?._variants;
        if (variants == null || !variants.TryGetValue(key, out var metadata))
        {
            return (variant.UnitName, parameters?.ClassName);
        }

        string shortName = string.IsNullOrWhiteSpace(metadata.ShortName)
            ? variant.UnitName : metadata.ShortName;
        string className = string.IsNullOrWhiteSpace(metadata.ClassName)
            ? parameters.ClassName : metadata.ClassName;

        return (shortName, className);
    }
}
