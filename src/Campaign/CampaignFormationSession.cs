using System;
using System.Linq;
using System.Reflection;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Generators;
using HarmonyLib;
using SeapowerUI;
using SeapowerUI.ViewModels;

namespace ExtendedFormationEditor.Campaign;

/// <summary>Local drafts for the formation tracked by the campaign map.</summary>
internal sealed class CampaignFormationSession
{
    // Sea Power moves its FormationEdited subscription to the newest model. Window focus
    // and loading order are not reliable indicators of which model it tracks.
    private static readonly FieldInfo TrackedWindow = AccessTools.Field(
        typeof(LinearCampaignMapViewModel), "_taskForceFormationWindow");

    private readonly LinearCampaignMapViewModel map;
    private readonly SeaPower.LinearCampaignEvent mission;
    private readonly LinearCampaignTaskForceFormationViewModel model;
    private readonly Unit[] units;
    private readonly string[] shipIds;
    private readonly LinearCampaignStandardTaskForceEntry standardForce;
    private readonly bool standardMap;
    private readonly BowLayoutEdits edits;
    private readonly CampaignFormationSave save;

    internal FormationSession Editing { get; }
    internal bool IsActive { get; private set; }
    internal bool HasPendingEdit => IsActive && edits.HasPending;

    internal CampaignFormationSession(LinearCampaignTaskForceFormationViewModel model)
    {
        this.model = model;
        map = CurrentMap;
        mission = map?.SelectedMission;
        Editing = new FormationSession(CampaignStations.Capture(model),
            BearingReference.RelativeToBow, model.Heading.Value);
        units = model.GroupOfUnits.Units.ToArray();
        shipIds = units.Select(unit => unit.LinearCampaignTag).ToArray();
        standardMap = map?.IsStandardCampaignMap == true;
        standardForce = standardMap ? map.SelectedStandardTaskForce : null;
        edits = new BowLayoutEdits(Editing.Stations);
        save = new CampaignFormationSave(model, () => IsActive && OwnsTarget());
        IsActive = OwnsTarget();
        foreach (var station in Editing.Stations)
        {
            station.SetEditable(IsActive);
        }
    }

    private static LinearCampaignMapViewModel CurrentMap =>
        LinearCampaignView.Instance?.DataContext as LinearCampaignMapViewModel;

    internal bool OwnsTarget()
    {
        if (map == null || CurrentMap != map || !ReferenceEquals(map.SelectedMission, mission) ||
            !ReferenceEquals(TrackedWindow?.GetValue(map), model))
        {
            return false;
        }

        if (standardMap && (standardForce == null ||
            map.SelectedStandardTaskForce != standardForce ||
            !map.StandardTaskForces.Contains(standardForce)))
        {
            return false;
        }

        return HasOriginalRoster();
    }

    private bool HasOriginalRoster()
    {
        var current = model.GroupOfUnits.Units;
        if (current.Count != units.Length || model.FormationStations.Count != units.Length)
        {
            return false;
        }

        for (int index = 0; index < units.Length; index++)
        {
            if (current[index] != units[index] ||
                model.FormationStations[index].Unit != units[index] ||
                current[index].LinearCampaignTag != shipIds[index])
            {
                return false;
            }
        }

        return true;
    }

    private bool MatchesDeploymentRoster()
    {
        if (!standardMap)
        {
            return MatchesMissionFormation();
        }

        // The standard editor takes ships in snapshot order, excluding aircraft and land units.
        var ships = standardForce.Snapshot.Items.Where(item => !item.IsAirUnit &&
            string.Equals(item.Category, "Ship", StringComparison.OrdinalIgnoreCase));

        return ships.Select(item => item.InstanceId).SequenceEqual(shipIds);
    }

    private bool MatchesMissionFormation()
    {
        // Mission-specific windows have no standard manager entry. Never infer the target
        // from the selected marker; verify the captured leader against the deployment group.
        var deployed = map.SelectedMissionTaskForceUnits;
        var leader = deployed.FirstOrDefault(unit => unit.IsFormationLeader &&
            unit.DeploymentKey == shipIds[0]);
        if (leader == null || string.IsNullOrWhiteSpace(leader.FormationKey))
        {
            return false;
        }

        var formation = deployed.Where(unit => unit.FormationKey == leader.FormationKey);

        return formation.Select(unit => unit.DeploymentKey).SequenceEqual(shipIds);
    }

    internal string CompleteEdit()
    {
        return IsActive ? edits.Complete() : null;
    }

    internal void CancelPendingEdit() => edits.Cancel();

    internal bool SubmitPendingEdit()
    {
        if (!HasPendingEdit)
        {
            return false;
        }

        if (!OwnsTarget() || !MatchesDeploymentRoster() || !float.IsFinite(model.Heading.Value))
        {
            throw new InvalidOperationException("Cannot verify the active campaign roster.");
        }

        edits.Submit(save.Submit);
        return true;
    }

    internal void Retire()
    {
        IsActive = false;
        edits.Cancel();
        foreach (var station in Editing.Stations)
        {
            station.SetEditable(false);
        }
    }

    internal bool TryGenerateLayout(Func<int, GeneratedLayout> generate, out string error)
    {
        error = "Formation changed. Reopen it to edit.";
        if (!IsActive || !OwnsTarget())
        {
            return false;
        }

        var followers = Editing.Stations.Where(station => station.IsEditable).ToArray();
        var layout = generate(followers.Length);

        return IsActive && OwnsTarget() && Editing.TrySetLayout(followers, layout, out error);
    }
}
