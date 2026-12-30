using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ExtendedFormationEditor.Campaign.UI;
using ExtendedFormationEditor.Core.Plot;
using Noesis;
using UniRx;
using FormationModel = SeapowerUI.ViewModels.LinearCampaignTaskForceFormationViewModel;
using FormationView = SeapowerUI.LinearCampaignTaskForceFormationView;

namespace ExtendedFormationEditor.Campaign;

/// <summary>Own only the replacement content, never the campaign window or its model.</summary>
internal sealed class CampaignEditor
{
    private readonly ManualLogSource log;
    private readonly Dictionary<FormationView, Action> restore = new();
    private CampaignEditorContent active;
    private StationSnapping lastSnapping = new();

    internal CampaignEditor(ManualLogSource log)
    {
        this.log = log;
    }

    internal void Open(FormationView view)
    {
        if (restore.ContainsKey(view) || view.DataContext is not FormationModel model ||
            view.Content is not StackPanel original)
        {
            return;
        }

        try
        {
            var session = new CampaignFormationSession(model);
            var content = new CampaignEditorContent(view, model.Name, session,
                lastSnapping.Copy(), exception => OnCommandError(session, exception));
            Attach(view, model, original, content);
            TrackContent(content);

            log.LogInfo($"Campaign editor: {model.Name}, {model.FormationStations.Count} ships, " +
                $"leader {model.LeaderName}, heading {model.Heading.Value}°, " +
                $"editable: {session.IsActive}.");
        }
        catch (Exception exception)
        {
            Close(view);
            log.LogWarning($"Using native campaign formation editor: {exception}");
        }
    }

    private void TrackContent(CampaignEditorContent content)
    {
        // Attaching content can synchronously close the view or load another one.
        if (!content.Session.IsActive)
        {
            return;
        }

        if (!content.Session.OwnsTarget())
        {
            content.MakeReadOnly();
            return;
        }

        RetireActive();
        active = content;
        // Keep only the preferences after close, not the window or its campaign model.
        lastSnapping = content.Snapping;
    }

    internal void Update()
    {
        var content = active;
        if (content == null)
        {
            return;
        }

        try
        {
            if (!content.Session.OwnsTarget())
            {
                RetireActive();
            }
            else if (content.SubmitPendingEdit())
            {
                log.LogInfo("Submitted campaign formation edit to Sea Power.");
            }
        }
        catch (Exception exception)
        {
            log.LogError(exception);
            // Native callbacks may already have written or replaced the active window.
            if (active == content)
            {
                active = null;
                content.MakeReadOnly("Save not confirmed. Reopen the formation to check it.");
            }
        }
    }

    private void OnCommandError(CampaignFormationSession session, Exception exception)
    {
        log.LogError(exception);
        if (active?.Session == session)
        {
            RetireActive();
        }
    }

    private void RetireActive()
    {
        // Clear ownership before releasing focus or capture can raise Noesis callbacks.
        var previous = active;
        active = null;
        previous?.MakeReadOnly();
    }

    private void Attach(FormationView view, FormationModel model, StackPanel original,
        CampaignEditorContent content)
    {
        // Heading is a ReactiveProperty: subscription also supplies the initial value.
        var heading = model.Heading.Subscribe(content.FollowHeading);
        void OnDisposed(object sender, System.EventArgs args) => Close(view);

        restore.Add(view, () =>
        {
            view.Unloaded -= OnUnloaded;
            view.DataContextChanged -= OnContextChanged;
            model.Disposed -= OnDisposed;
            heading.Dispose();
            if (active == content)
            {
                active = null;
            }

            content.Disconnect();
            if (view.Content is Grid current && current == content.Root)
            {
                view.Content = original;
            }
        });

        view.Unloaded += OnUnloaded;
        view.DataContextChanged += OnContextChanged;
        model.Disposed += OnDisposed;
        view.Content = content.Root;
    }

    private void OnUnloaded(object sender, RoutedEventArgs args) => Close((FormationView)sender);

    private void OnContextChanged(object sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FormationView)sender;
        Close(view);
        if (view.IsLoaded)
        {
            Open(view);
        }
    }

    private void Close(FormationView view)
    {
        if (!restore.TryGetValue(view, out var restoreContent))
        {
            return;
        }

        restore.Remove(view);
        try
        {
            restoreContent();
        }
        catch (Exception exception)
        {
            log.LogWarning($"Could not restore native campaign content: {exception}");
        }
    }

    internal void CloseAll()
    {
        foreach (var view in new List<FormationView>(restore.Keys))
        {
            Close(view);
        }
    }
}
