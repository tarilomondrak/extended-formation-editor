using System;
using System.Collections.Generic;
using ExtendedFormationEditor.Core.Editing;
using SeaPower;
using SeapowerUI.ViewModels;

namespace ExtendedFormationEditor.Campaign;

/// <summary>Stage geographic positions before notifying the native model once.</summary>
internal sealed class CampaignFormationSave
{
    private readonly LinearCampaignTaskForceFormationViewModel model;
    private readonly Func<bool> ownsTarget;

    internal CampaignFormationSave(LinearCampaignTaskForceFormationViewModel model,
        Func<bool> ownsTarget)
    {
        this.model = model;
        this.ownsTarget = ownsTarget;
    }

    internal void Submit(IReadOnlyList<BowStationChange> changes)
    {
        float heading = model.Heading.Value;
        VerifyTarget(heading);
        var group = model.GroupOfUnits;
        var anchor = group.Units[0].UnitGeoPosition;
        var positions = StagePositions(changes, anchor, heading);

        // Unit setters raise synchronous notifications. Never notify a replacement window.
        foreach (var station in positions)
        {
            VerifyTarget(heading);
            station.follower.UnitGeoPosition = station.position;
        }

        VerifyTarget(heading);
        // SelectedFormationType would fire an extra save. Leave native spacing untouched.
        group.GroupFormationType = MissionEditorViewModel.FormationType.Loose;
        VerifyTarget(heading);
        model.NotifyFormationEdited();
    }

    private List<(Unit follower, GeoPosition position)> StagePositions(
        IReadOnlyList<BowStationChange> changes, GeoPosition anchor, float heading)
    {
        var positions = new List<(Unit, GeoPosition)>();
        foreach (var change in changes)
        {
            var position = Project(anchor, heading, change);
            positions.Add((model.GroupOfUnits.Units[change.Index], position));
        }

        return positions;
    }

    private void VerifyTarget(float heading)
    {
        if (!float.IsFinite(heading) || model.Heading.Value != heading || !ownsTarget())
        {
            throw new InvalidOperationException("Campaign formation changed during submission.");
        }
    }

    private static GeoPosition Project(GeoPosition anchor, float heading, BowStationChange change)
    {
        var (starboardNm, aheadNm) = change.OffsetNm;
        // StationPosition rotates the local offsets by the leader's heading exactly once.
        var position = Utils.StationPosition(anchor, starboardNm, aheadNm, heading);
        if (!double.IsFinite(position.Latitude) || !double.IsFinite(position.Longitude))
        {
            throw new InvalidOperationException("Invalid campaign station position.");
        }

        return position;
    }
}
