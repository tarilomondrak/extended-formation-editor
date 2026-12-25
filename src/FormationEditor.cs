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
    private readonly List<StationRow> rows = new();
    private EditorWindow window;
    private UnitFormation menuFormation;
    private FormationSnapshot snapshot;
    private BearingReference selectedReference;
    private float nextLiveUpdate;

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
        if (window.Stations.FocusedField == null || !Input.GetKeyDown(KeyCode.Tab))
        {
            return;
        }

        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
            Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
        {
            return;
        }

        bool backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        window.Stations.MoveFieldFocus(backwards);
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

        var stations = new StationPanel(host, OnCommandError, ChangeBearingReference,
            () => LoadFormation(), Apply);
        var plot = new FormationPlot(host, snapping);
                window = new EditorWindow(host, stations, plot, ClearEditorSession);
        stations.ActiveStationChanged += window.Plot.HighlightStation;
        stations.FieldLostFocus += window.Plot.ExpandAfterEdit;
        LoadMenuFormation(formation);
        window.Show();
    }

    private void ReuseWindow(UnitFormation formation)
    {
        window.BringToFront();
        bool renamed = window.Stations.Summary.NameDraft?.HasChanges == true;
        if (ModeChanged || renamed || rows.Any(row => row.HasChanges))
        {
            if (formation != menuFormation)
            {
                window.Stations.SetStatus("Apply or revert edits before switching formations.");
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
        window.Stations.SetStatus("Operation stopped. Check stations and log before retrying.");
        snapshot = null;
    }

    private void ClearEditorSession()
    {
        window?.Stations.ReleaseFocus();
        rows.Clear();
        window = null;
        menuFormation = null;
        snapshot = null;
    }

    private void ChangeBearingReference(BearingReference reference)
    {
        if (rows.Any(row => row.HasChanges))
        {
            window.Stations.SetStatus("Apply or revert edits before switching bearings.");
            return;
        }

        if (snapshot == null || !snapshot.IsCurrent())
        {
            window.Stations.SetStatus("Formation changed. Click Revert to reload it.");
            return;
        }

        LoadFormation(reference);
    }

    private void LoadFormation(BearingReference? previewReference = null)
    {
        UnitFormation formation = menuFormation;
        window.Stations.ClearStations();
        window.Plot.ClearStations();
        rows.Clear();
        snapshot = null;

        if (!FormationSnapshot.CanOpen(formation))
        {
            window.Stations.Summary.Load(null);
            window.Stations.SetStatus(
                "Formation unavailable. Open another formation from its menu.");
            return;
        }

        // A bearing preview rebuilds station rows, but must preserve a pending rename.
        if (!previewReference.HasValue)
        {
            window.Stations.Summary.Load(formation.Name);
        }

        snapshot = new FormationSnapshot(formation);
        selectedReference = previewReference ?? snapshot.StoredReference;
        window.Stations.SetBearingReference(selectedReference, ModeChanged);
        float headingDegrees = snapshot.HeadingDegrees;
        UpdateFormationSummary(headingDegrees);
        PopulateRows(headingDegrees);
        window.Plot.ShowAssignments(rows, snapshot, headingDegrees);
        window.Stations.SetStatus(ModeChanged
            ? "Apply to change station keeping. Revert to keep the current mode."
            : $"±{Polar.MaximumBearingDegrees} degrees, range above 0 to " +
                $"{Polar.MaximumRangeNm} NM.");
    }

    private void PopulateRows(float headingDegrees)
    {
        // Keep the game's ordering among followers. Empty stations have no ship to edit.
        var leaderFirst = snapshot.Formation.Stations
            .OrderByDescending(station => station == snapshot.Leader);

        foreach (Station station in leaderFirst)
        {
            if (station.UnitObject != null)
            {
                var row = new StationRow(
                    window.Stations, station, snapshot, selectedReference, headingDegrees);
                row.DraftChanged += window.Plot.OnDraftChanged;
                rows.Add(row);
            }
        }
    }

    private void UpdateFormationSummary(float headingDegrees)
    {
        string heading = Polar.FormatBearing(headingDegrees);

        // Sea Power initializes the speed limit to float.MaxValue before evaluating members.
        float speedKnots = snapshot.Formation.MaxFormationSpeed.Value;
        string speed = speedKnots >= 0 && speedKnots < float.MaxValue
            ? $"{speedKnots:0.#} kt" : "—";
        window.Stations.Summary.Refresh(snapshot.Formation.Name,
            $"Leader heading: {heading}° · Max speed: {speed}");
    }

    private void UpdateLiveStateIfDue()
    {
        // Unscaled time keeps the UI refresh interval independent of game speed.
        if (Time.unscaledTime < nextLiveUpdate)
        {
            return;
        }

        nextLiveUpdate = Time.unscaledTime + LiveUpdateIntervalSeconds;
        if (!snapshot.IsCurrent())
        {
            return;
        }

        float headingDegrees = snapshot.HeadingDegrees;
        UpdateFormationSummary(headingDegrees);

        foreach (StationRow row in rows)
        {
            if (row.RefreshEditability(snapshot, window.Stations))
            {
                window.Plot.UpdateFollowerStyle(row);
            }

            row.FollowHeading(snapshot, selectedReference, headingDegrees,
                window.Stations.FocusedField);
        }

        window.Plot.FollowHeading(headingDegrees);
    }

    private void Apply()
    {
        if (snapshot == null)
        {
            window.Stations.SetStatus("Formation changed. Click Revert to reload it.");
            return;
        }

        bool modeChanged = ModeChanged;
        var service = new StationOrderService(snapshot, selectedReference);
        FormationNameDraft name = window.Stations.Summary.NameDraft;
        if (!name.TryPrepare(snapshot.Formation.Name, out string replacement, out string error) ||
            !service.TryApply(menuFormation, rows, out int stationCount, out error))
        {
            window.Stations.SetStatus(error);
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

        window.Stations.SetStatus(message);
        log.LogInfo(message);
    }
}
