using System;
using HarmonyLib;
using Noesis;
using SeapowerUI;

namespace ExtendedFormationEditor.Campaign.Patches;

/// <summary>Both campaign commands create this control inside the native window template.</summary>
[HarmonyPatch(typeof(LinearCampaignTaskForceFormationView), MethodType.Constructor)]
internal static class CampaignFormationView
{
    internal static Action<LinearCampaignTaskForceFormationView> Open;

    [HarmonyPostfix]
    private static void Postfix(LinearCampaignTaskForceFormationView __instance)
    {
        // The constructor loads XAML before the template supplies the inherited data context.
        __instance.Loaded += OnLoaded;
    }

    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        Open?.Invoke((LinearCampaignTaskForceFormationView)sender);
    }
}
