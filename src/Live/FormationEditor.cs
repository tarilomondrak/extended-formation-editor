using System;
using System.Collections.Generic;

using BepInEx.Logging;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Editing;
using ExtendedFormationEditor.Core.Plot;
using ExtendedFormationEditor.Live.UI;
using ExtendedFormationEditor.UI;
using ExtendedFormationEditor.UI.Plot;
using SeaPower;
using SeapowerUI;
using UnityEngine;

namespace ExtendedFormationEditor.Live;

/// <summary>Coordinates the active window, its menu target and the editing session.</summary>
internal sealed class FormationEditor
{
    private const float LiveUpdateIntervalSeconds = 0.2f;

    private readonly ManualLogSource log;
    private readonly StationSnapping snapping = new();
    private readonly EditorKeyClaims keyClaims = new();
    private EditorWindow window;
    private UnitFormation menuFormation;
    private LiveFormationSession session;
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
            keyClaims.Update();
            if (window != null && !window.HostIsLoaded)
            {
                DetachWindow();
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
            Close();
        }
    }

    private void HandleTabNavigation()
    {
        // MainGameView consumes Tab during PreviewKeyDown, before Noesis fields see it.
        if (!IsEditingText || !Input.GetKeyDown(KeyCode.Tab))
        {
            return;
        }

        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
            Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
        {
            return;
        }

        bool backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        keyClaims.Claim(KeyCode.Tab);
        window.Panel.Navigation.MoveFieldFocus(backwards);
    }

    internal void Close()
    {
        EditorWindow closing = window;
        if (closing != null)
        {
            // CloseWindowNow raises OnClosed synchronously before removing the native window.
            DetachWindow();
            TryCleanup(closing.Close);
        }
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
            DetachWindow();
        }

        if (window != null)
        {
            ReuseWindow(formation);
            return;
        }

        AttachWindow(host);
        try
        {
            LoadMenuFormation(formation);
            window.Show();
        }
        catch
        {
            Close();
            throw;
        }
    }

    private void AttachWindow(MainGameView host)
    {
        var plot = new FormationPlot(host, snapping, CanZoomWithWheel);
        window = new EditorWindow(host, plot);

        window.Panel.Navigation.EnterConsumed += keyClaims.ClaimEnter;
        window.Closed += DetachWindow;
        window.CommandFailed += OnCommandError;
        window.ReferenceRequested += ChangeBearingReference;
        window.RevertRequested += Revert;
        window.ApplyRequested += Apply;
    }

    private static bool CanZoomWithWheel()
    {
        // Optical zoom reads Unity input directly. World displays bypass the UI mouse guard.
        if (!Singleton<CameraManager>.InstanceExists())
        {
            return true;
        }

        var camera = Singleton<CameraManager>.Instance;

        return !camera.IsOpticalViewActive && !camera.MouseOnWorldDisplay;
    }

    private void ReuseWindow(UnitFormation formation)
    {
        window.BringToFront();
        if (session?.Invalidated == true)
        {
            // Keep the recovery instructions visible until Revert or Close.
            return;
        }

        if (session?.HasChanges == true || window.Panel.Generator.ValidationError != null)
        {
            if (formation != menuFormation)
            {
                window.Footer.SetStatus("Apply or revert edits before switching formations.");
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
        InvalidateSession("Operation stopped. Click Revert to reload and check orders.");
    }

    private void InvalidateSession(string message)
    {
        session?.Invalidate();
        TryCleanup(window.Plot.CancelDrag);
        TryCleanup(window.Panel.Navigation.EndEditing);
        window.SetEditingEnabled(false);
        window.Footer.SetStatus(message);
    }

    private void DetachWindow()
    {
        EditorWindow previous = window;
        if (previous == null)
        {
            return;
        }

        // Disconnect commands before releasing capture or focus can trigger Noesis events.
        previous.Panel.Navigation.EnterConsumed -= keyClaims.ClaimEnter;
        keyClaims.Clear();
        previous.Closed -= DetachWindow;
        previous.CommandFailed -= OnCommandError;
        previous.ReferenceRequested -= ChangeBearingReference;
        previous.RevertRequested -= Revert;
        previous.ApplyRequested -= Apply;
        previous.Panel.Generator.Unbind();

        session = null;
        window = null;
        menuFormation = null;

        TryCleanup(previous.Plot.CancelDrag);
        TryCleanup(previous.Panel.Navigation.ReleaseFocus);
    }

    private void TryCleanup(Action cleanup)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            // A failed redraw must not prevent the remaining native cleanup steps.
            log.LogError(exception);
        }
    }

    private bool EnsureCurrentSession()
    {
        if (session == null || session.Invalidated)
        {
            return false;
        }

        if (!session.Snapshot.IsCurrent())
        {
            InvalidateSession("Formation changed. Click Revert to reload it.");
            return false;
        }

        return true;
    }

    private void ChangeBearingReference(BearingReference reference)
    {
        if (!EnsureCurrentSession())
        {
            return;
        }

        if (session.Editing.HasStationChanges || window.Panel.Generator.ValidationError != null)
        {
            window.Footer.SetStatus("Apply or revert edits before switching bearings.");
            return;
        }

        LoadFormation(reference);
    }

    private void Revert() => LoadFormation();

    private void LoadFormation(BearingReference? previewReference = null)
    {
        // A reference preview rebuilds the rows but must not discard a pending rename.
        FormationNameDraft pendingName = previewReference.HasValue ? session.Name : null;
        window.Panel.ClearAssignments();
        window.Plot.ClearStations();
        session = null;

        if (!FormationSnapshot.CanOpen(menuFormation))
        {
            window.SetEditingEnabled(false);
            window.Header.Load(null);
            window.Footer.SetStatus(
                "Formation unavailable. Open another formation from its menu.");
            return;
        }

        session = new LiveFormationSession(menuFormation, previewReference, pendingName);
        session.EditabilityChanged += window.Panel.Stations.RefreshEditability;
        session.EditabilityChanged += window.Plot.UpdateFollowerStyle;
        session.Editing.LayoutChanged += window.Plot.OnDraftChanged;
        window.Panel.Generator.Bind(session.Editing, session.TryGenerateLayout);
        window.Header.Load(session.Name);
        ShowStationAssignments();
        window.SetEditingEnabled(true);
        ShowEditingInstructions();
    }

    private void ShowStationAssignments()
    {
        FormationSession editing = session.Editing;
        window.Footer.SetWaypointWarning(session.ReferenceChanged);
        window.Header.SetBearingReference(editing.SelectedReference);
        UpdateFormationSummary();
        foreach (EditableStation station in editing.Stations)
        {
            window.Panel.Stations.AddStation(station);
        }

        window.Plot.ShowAssignments(
            editing.Stations, editing.SelectedReference, editing.HeadingDegrees);
    }

    private void ShowEditingInstructions()
    {
        window.Footer.SetStatus(session.ReferenceChanged
            ? "Apply to change station keeping. Revert to keep the current mode."
            : $"±{Polar.MaximumBearingDegrees} degrees, range above 0 to " +
                $"{Polar.MaximumRangeNm} NM.");
    }

    private void UpdateFormationSummary()
    {
        string heading = Polar.FormatBearing(session.Editing.HeadingDegrees);

        // Sea Power initializes the speed limit to float.MaxValue before evaluating members.
        float speedKnots = session.Snapshot.Formation.MaxFormationSpeed.Value;
        string speed = speedKnots >= 0 && speedKnots < float.MaxValue
            ? $"{speedKnots:0.#} kt" : "—";

        window.Header.Refresh($"Leader heading: {heading}° · Max speed: {speed}");
    }

    private void UpdateLiveStateIfDue()
    {
        // Unscaled time keeps the UI refresh interval independent of game speed.
        if (Time.unscaledTime < nextLiveUpdateSeconds)
        {
            return;
        }

        nextLiveUpdateSeconds = Time.unscaledTime + LiveUpdateIntervalSeconds;
        if (!EnsureCurrentSession())
        {
            return;
        }

        FormationPanel panel = window.Panel;
        session.Refresh(
            panel.Stations.EditingBearing, window.Header.NameField.IsKeyboardFocusWithin);
        panel.Generator.RefreshAvailability();
        UpdateFormationSummary();
        window.Plot.FollowHeading(session.Editing.HeadingDegrees);
    }

    private void Apply()
    {
        if (!EnsureCurrentSession())
        {
            return;
        }

        // A failed generation leaves the last valid drafts intact, even on Stations.
        if (window.Panel.Generator.ValidationError is string generatorError)
        {
            window.Footer.SetStatus(generatorError);
            return;
        }

        bool modeChanged = session.ReferenceChanged;
        FormationSnapshot snapshot = session.Snapshot;
        var service = new StationOrderService(snapshot, session.Editing.SelectedReference);
        string currentName = snapshot.Formation.Name;
        if (!session.Name.TryPrepare(currentName, out string replacement, out string error) ||
            !service.TryApply(menuFormation, session.LiveStations, out int stationCount, out error))
        {
            window.Footer.SetStatus(error);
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

        window.Footer.SetStatus(message);
        log.LogInfo(message);
    }
}
