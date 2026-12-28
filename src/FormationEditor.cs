using System;
using System.Collections.Generic;

using BepInEx.Logging;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.UI;
using SeaPower;
using SeapowerUI;
using UnityEngine;

namespace ExtendedFormationEditor;

/// <summary>Coordinates the active window, its menu target and the editing session.</summary>
internal sealed class FormationEditor
{
    private const float LiveUpdateIntervalSeconds = 0.2f;

    private readonly ManualLogSource log;
    private readonly StationSnapping snapping = new();
    private EditorWindow window;
    private UnitFormation menuFormation;
    private FormationSession session;
    private float nextLiveUpdateSeconds;

    internal bool IsEditingText =>
        window?.Panel.Navigation.FocusedField?.IsKeyboardFocusWithin == true;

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
            else if (window != null && session?.Invalidated == false)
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
        panel.BindPlot(plot);
        LoadMenuFormation(formation);
        window.Show();
    }

    private void ReuseWindow(UnitFormation formation)
    {
        window.BringToFront();
        if (session?.HasChanges == true || window.Panel.Generator.ValidationError != null)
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
        window.Panel.ShowStations();
        LoadFormation();
    }

    private void OnCommandError(Exception exception)
    {
        log.LogError(exception);
        window.Panel.Footer.SetStatus("Operation stopped. Check stations and log before retrying.");
        session?.Invalidate();
    }

    private void ClearEditorSession()
    {
        window?.Panel.Navigation.ReleaseFocus();
        session = null;
        window = null;
        menuFormation = null;
    }

    private void ChangeBearingReference(BearingReference reference)
    {
        if (session?.HasStationChanges == true || window.Panel.Generator.ValidationError != null)
        {
            window.Panel.Footer.SetStatus("Apply or revert edits before switching bearings.");
            return;
        }

        if (session == null || session.Invalidated || !session.Snapshot.IsCurrent())
        {
            window.Panel.Footer.SetStatus("Formation changed. Click Revert to reload it.");
            return;
        }

        LoadFormation(reference);
    }

    private void LoadFormation(BearingReference? previewReference = null)
    {
        // A reference preview rebuilds the rows but must not discard a pending rename.
        FormationNameDraft pendingName = previewReference.HasValue ? session.Name : null;
        window.Panel.ClearAssignments();
        window.Plot.ClearStations();
        session = null;

        if (!FormationSnapshot.CanOpen(menuFormation))
        {
            window.Panel.Header.Load(null);
            window.Panel.Footer.SetStatus(
                "Formation unavailable. Open another formation from its menu.");
            return;
        }

        session = new FormationSession(menuFormation, previewReference, pendingName);
        session.EditabilityChanged += window.Panel.Stations.RefreshEditability;
        session.EditabilityChanged += window.Plot.UpdateFollowerStyle;
        session.LayoutChanged += window.Plot.OnDraftChanged;
        window.Panel.Generator.Bind(session);
        window.Panel.Header.Load(session.Name);
        ShowStationAssignments();
        ShowEditingInstructions();
    }

    private void ShowStationAssignments()
    {
        window.Panel.SetBearingReference(session.SelectedReference, session.ReferenceChanged);
        UpdateFormationSummary();
        foreach (EditableStation station in session.Stations)
        {
            window.Panel.Stations.AddStation(station);
        }

        window.Plot.ShowAssignments(
            session.Stations, session.SelectedReference, session.HeadingDegrees);
    }

    private void ShowEditingInstructions()
    {
        window.Panel.Footer.SetStatus(session.ReferenceChanged
            ? "Apply to change station keeping. Revert to keep the current mode."
            : $"±{Polar.MaximumBearingDegrees} degrees, range above 0 to " +
                $"{Polar.MaximumRangeNm} NM.");
    }

    private void UpdateFormationSummary()
    {
        string heading = Polar.FormatBearing(session.HeadingDegrees);

        // Sea Power initializes the speed limit to float.MaxValue before evaluating members.
        float speedKnots = session.Snapshot.Formation.MaxFormationSpeed.Value;
        string speed = speedKnots >= 0 && speedKnots < float.MaxValue
            ? $"{speedKnots:0.#} kt" : "—";

        window.Panel.Header.Refresh($"Leader heading: {heading}° · Max speed: {speed}");
    }

    private void UpdateLiveStateIfDue()
    {
        // Unscaled time keeps the UI refresh interval independent of game speed.
        if (Time.unscaledTime < nextLiveUpdateSeconds)
        {
            return;
        }

        nextLiveUpdateSeconds = Time.unscaledTime + LiveUpdateIntervalSeconds;
        if (!session.Snapshot.IsCurrent())
        {
            return;
        }

        FormationPanel panel = window.Panel;
        session.Refresh(
            panel.Stations.EditingBearing, panel.Header.NameField.IsKeyboardFocusWithin);
        UpdateFormationSummary();
        window.Plot.FollowHeading(session.HeadingDegrees);
    }

    private void Apply()
    {
        if (session == null || session.Invalidated)
        {
            window.Panel.Footer.SetStatus("Formation changed. Click Revert to reload it.");
            return;
        }

        // A failed generation leaves the last valid drafts intact, even on Stations.
        if (window.Panel.Generator.ValidationError is string generatorError)
        {
            window.Panel.Footer.SetStatus(generatorError);
            return;
        }

        bool modeChanged = session.ReferenceChanged;
        FormationSnapshot snapshot = session.Snapshot;
        var service = new StationOrderService(snapshot, session.SelectedReference);
        string currentName = snapshot.Formation.Name;
        if (!session.Name.TryPrepare(currentName, out string replacement, out string error) ||
            !service.TryApply(menuFormation, session.Stations, out int stationCount, out error))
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
