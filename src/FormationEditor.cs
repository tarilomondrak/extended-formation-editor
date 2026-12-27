using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.UI;
using SeaPower;
using SeapowerUI;
using UnityEngine;

namespace ExtendedFormationEditor;

/// <summary>Owns the active editor window, menu target and uncommitted formation edits.</summary>
internal sealed class FormationEditor
{
    private const float LiveUpdateIntervalSeconds = 0.2f;

    private readonly ManualLogSource log;
    private readonly StationSnapping snapping = new();
    private readonly List<EditableStation> stations = new();
    private EditorWindow window;
    private UnitFormation menuFormation;
    private FormationSnapshot snapshot;
    private BearingReference selectedReference;
    private float nextLiveUpdateSeconds;

    private bool ModeChanged => snapshot != null && selectedReference != snapshot.StoredReference;

    internal FormationEditor(ManualLogSource log)
    {
        this.log = log;
    }

    internal void Update()
    {
        try
        {
            if (window != null && !window.HostIsLoaded)
            {
                ClearEditorSession();
            }
            else if (window != null && snapshot != null)
            {
                HandleTabNavigation();
                UpdateLiveStateIfDue();
            }
        }
        catch (Exception exception)
        {
            log.LogError(exception);
            ClearEditorSession();
        }
    }

    private void HandleTabNavigation()
    {
        // MainGameView consumes Tab during PreviewKeyDown, before Noesis fields see it.
        if (window.Panel.Navigation.FocusedField == null || !Input.GetKeyDown(KeyCode.Tab))
        {
            return;
        }

        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
            Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
        {
            return;
        }

        bool backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        window.Panel.Navigation.MoveFieldFocus(backwards);
    }

    internal void Close()
    {
        window?.Close();
    }

    internal void OpenWindow(UnitFormation formation)
    {
        MainGameView host = MainGameView.Instance;
        if (host == null || !host.IsLoaded || !FormationSnapshot.CanOpen(formation))
        {
            return;
        }

        if (window != null && !window.HostIsLoaded)
        {
            ClearEditorSession();
        }

        if (window != null)
        {
            ReuseWindow(formation);
            return;
        }

        var panel = new FormationPanel(host, OnCommandError, ChangeBearingReference,
            () => LoadFormation(), Apply);
        var plot = new FormationPlot(host, snapping);
        window = new EditorWindow(host, panel, plot, ClearEditorSession);
        plot.BearingFocusRequested += station => panel.Stations.RowFor(station).SelectBearing();
        panel.Stations.ActiveStationChanged += window.Plot.HighlightStation;
        panel.Stations.FieldLostFocus += window.Plot.ExpandAfterEdit;
        LoadMenuFormation(formation);
        window.Show();
    }

    private void ReuseWindow(UnitFormation formation)
    {
        window.BringToFront();
        bool renamed = window.Panel.Header.NameDraft?.HasChanges == true;
        if (ModeChanged || renamed || stations.Any(station => station.HasChanges))
        {
            if (formation != menuFormation)
            {
                window.Panel.Footer.SetStatus("Apply or revert edits before switching formations.");
            }

            return;
        }

        LoadMenuFormation(formation);
    }

    private void LoadMenuFormation(UnitFormation formation)
    {
        // A right-click does not necessarily change the map or camera selection.
        // Keep all subsequent commands bound to the menu's formation.
        menuFormation = formation;
        LoadFormation();
    }

    private void OnCommandError(Exception exception)
    {
        log.LogError(exception);
        window.Panel.Footer.SetStatus("Operation stopped. Check stations and log before retrying.");
        snapshot = null;
    }

    private void ClearEditorSession()
    {
        window?.Panel.Navigation.ReleaseFocus();
        stations.Clear();
        window = null;
        menuFormation = null;
        snapshot = null;
    }

    private void ChangeBearingReference(BearingReference reference)
    {
        if (stations.Any(station => station.HasChanges))
        {
            window.Panel.Footer.SetStatus("Apply or revert edits before switching bearings.");
            return;
        }

        if (snapshot == null || !snapshot.IsCurrent())
        {
            window.Panel.Footer.SetStatus("Formation changed. Click Revert to reload it.");
            return;
        }

        LoadFormation(reference);
    }

    private void LoadFormation(BearingReference? previewReference = null)
    {
        UnitFormation formation = menuFormation;
        ClearStationEdits();

        if (!FormationSnapshot.CanOpen(formation))
        {
            window.Panel.Header.Load(null);
            window.Panel.Footer.SetStatus(
                "Formation unavailable. Open another formation from its menu.");
            return;
        }

        // A bearing preview rebuilds station rows, but must preserve a pending rename.
        if (!previewReference.HasValue)
        {
            window.Panel.Header.Load(formation.Name);
        }

        snapshot = new FormationSnapshot(formation);
        selectedReference = previewReference ?? snapshot.StoredReference;
        ShowStationAssignments();
        ShowEditingInstructions();
    }

    private void ClearStationEdits()
    {
        window.Panel.Stations.ClearStations();
        window.Plot.ClearStations();
        stations.Clear();
        snapshot = null;
    }

    private void ShowStationAssignments()
    {
        window.Panel.SetBearingReference(selectedReference, ModeChanged);

        // Keep the summary, numeric fields and plot in the same frame during a turn.
        float headingDegrees = snapshot.HeadingDegrees;
        UpdateFormationSummary(headingDegrees);
        PopulateStations(headingDegrees);

        StationPanel panel = window.Panel.Stations;
        foreach (EditableStation station in stations)
        {
            panel.AddStation(station);
            station.CoordinatesChanged += window.Plot.OnDraftChanged;
        }

        window.Plot.ShowAssignments(stations, selectedReference, headingDegrees);
    }

    private void ShowEditingInstructions()
    {
        window.Panel.Footer.SetStatus(ModeChanged
            ? "Apply to change station keeping. Revert to keep the current mode."
            : $"±{Polar.MaximumBearingDegrees} degrees, range above 0 to " +
                $"{Polar.MaximumRangeNm} NM.");
    }

    private void PopulateStations(float headingDegrees)
    {
        // Keep the game's ordering among followers. Empty stations have no ship to edit.
        var leaderFirst = snapshot.Formation.Stations
            .OrderByDescending(station => station == snapshot.Leader);

        foreach (Station station in leaderFirst)
        {
            if (station.UnitObject == null)
            {
                continue;
            }

            stations.Add(new EditableStation(station, snapshot, selectedReference, headingDegrees));
        }
    }

    private void UpdateFormationSummary(float headingDegrees)
    {
        string heading = Polar.FormatBearing(headingDegrees);

        // Sea Power initializes the speed limit to float.MaxValue before evaluating members.
        float speedKnots = snapshot.Formation.MaxFormationSpeed.Value;
        string speed = speedKnots >= 0 && speedKnots < float.MaxValue
            ? $"{speedKnots:0.#} kt" : "—";
        window.Panel.Header.Refresh(snapshot.Formation.Name,
            $"Leader heading: {heading}° · Max speed: {speed}");
    }

    private void UpdateLiveStateIfDue()
    {
        // Unscaled time keeps the UI refresh interval independent of game speed.
        if (Time.unscaledTime < nextLiveUpdateSeconds)
        {
            return;
        }

        nextLiveUpdateSeconds = Time.unscaledTime + LiveUpdateIntervalSeconds;
        if (!snapshot.IsCurrent())
        {
            return;
        }

        float headingDegrees = snapshot.HeadingDegrees;
        UpdateFormationSummary(headingDegrees);

        foreach (EditableStation station in stations)
        {
            RefreshStation(station, headingDegrees);
        }

        window.Plot.FollowHeading(headingDegrees);
    }

    private void RefreshStation(EditableStation station, float headingDegrees)
    {
        StationRow row = window.Panel.Stations.RowFor(station);
        EditorFieldNavigation navigation = window.Panel.Navigation;
        if (station.RefreshEditability())
        {
            row.RefreshEditability(navigation);
            window.Plot.UpdateFollowerStyle(station);
        }

        row.FollowHeading(headingDegrees, navigation.FocusedField);
    }

    private void Apply()
    {
        if (snapshot == null)
        {
            window.Panel.Footer.SetStatus("Formation changed. Click Revert to reload it.");
            return;
        }

        bool modeChanged = ModeChanged;
        var service = new StationOrderService(snapshot, selectedReference);
        FormationNameDraft name = window.Panel.Header.NameDraft;
        if (!name.TryPrepare(snapshot.Formation.Name, out string replacement, out string error) ||
            !service.TryApply(menuFormation, stations, out int stationCount, out error))
        {
            window.Panel.Footer.SetStatus(error);
            return;
        }

        if (replacement != null)
        {
            snapshot.Formation.Name = replacement;
        }

        LoadFormation();
        ReportChanges(modeChanged, stationCount, replacement != null);
    }

    private void ReportChanges(bool modeChanged, int stationCount, bool renamed)
    {
        var changes = new List<string>();
        if (renamed)
        {
            changes.Add("Formation renamed.");
        }

        if (modeChanged)
        {
            changes.Add($"Station keeping changed. Updated {stationCount} follower(s).");
        }
        else if (stationCount > 0)
        {
            changes.Add($"Updated {stationCount} station(s).");
        }

        string message = changes.Count == 0 ? "No changes." : string.Join(" ", changes);

        window.Panel.Footer.SetStatus(message);
        log.LogInfo(message);
    }
}
