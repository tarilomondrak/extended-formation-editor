using System;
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
    private const string Version = "1.0.1";

    private readonly Harmony harmony = new(PluginId);
    private FormationEditor editor;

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
            FormationMenus.Uninstall(harmony);
        }
    }

    // Unity continues calling Update while the simulation is paused.
    private void Update()
    {
        editor?.Update();
    }

    private void OnDestroy()
    {
        FormationMenus.Uninstall(harmony);
        editor?.Close();
    }
}
