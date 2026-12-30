using System;
using ExtendedFormationEditor.Campaign;
using ExtendedFormationEditor.Campaign.Patches;
using ExtendedFormationEditor.Live;
using ExtendedFormationEditor.Live.Patches;
using BepInEx;
using HarmonyLib;

namespace ExtendedFormationEditor;

/// <summary>
/// BepInEx entry point. Unity invokes these callbacks on the main thread, where it
/// is safe to access the game and Noesis.
/// </summary>
[BepInPlugin(PluginId, DisplayName, Version)]
public sealed class Plugin : BaseUnityPlugin
{
    private const string PluginId = "io.github.tarilomondrak.extendedformationeditor";
    internal const string DisplayName = "Extended Formation Editor";
    private const string Version = "1.2.0";

    private readonly Harmony harmony = new(PluginId);
    private FormationEditor editor;
    private CampaignEditor campaign;

    private void Awake()
    {
        try
        {
            editor = new FormationEditor(Logger);
            FormationMenus.Install(harmony, editor.OpenWindow, Logger);
            Logger.LogInfo($"{DisplayName} {Version} ready. Edit Formation hooks enabled.");
        }
        catch (Exception exception)
        {
            Logger.LogError(exception);
            RemovePatches();
            return;
        }

        InstallZoomGuard();
        InstallCampaignEditor();
    }

    private void InstallCampaignEditor()
    {
        try
        {
            campaign = new CampaignEditor(Logger);
            harmony.PatchAll(typeof(CampaignFormationView));
            CampaignFormationView.Open = campaign.Open;
        }
        catch (Exception exception)
        {
            Logger.LogWarning($"Campaign formation editor unavailable: {exception}");
        }
    }

    private void InstallZoomGuard()
    {
        try
        {
            harmony.PatchAll(typeof(EditorZoomInput));
            EditorZoomInput.Editor = editor;
            if (!EditorZoomInput.KeypadMinusMatched)
            {
                Logger.LogWarning("No KeypadMinus input read found in " +
                    "CameraBase.handleFOVZoomOverride. Numpad minus may zoom the camera " +
                    "while typing in the formation editor.");
            }
        }
        catch (Exception exception)
        {
            // A changed camera implementation must not disable the editor itself.
            Logger.LogWarning($"Could not filter camera zoom while typing: {exception}");
        }
    }

    // Unity continues calling Update while the simulation is paused.
    private void Update()
    {
        editor?.Update();
        campaign?.Update();
    }

    private void OnDestroy()
    {
        RemovePatches();
        editor?.Close();
        campaign?.CloseAll();
    }

    private void RemovePatches()
    {
        CampaignFormationView.Open = null;
        EditorZoomInput.Editor = null;
        FormationMenus.ClearCallbacks();

        try
        {
            harmony.UnpatchSelf();
        }
        catch (Exception exception)
        {
            Logger.LogError($"Could not remove formation editor patches: {exception}");
        }
    }
}
