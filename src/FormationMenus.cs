using System;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using SeaPower;
using SeapowerUI.ViewModels;
using MenuItems = TrulyObservableCollection<SeapowerUI.ViewModels.ContextMenuItem>;

namespace ExtendedFormationEditor;

/// <summary>
/// Sea Power builds separate menus for formation headers and individual ships.
/// Redirect Edit Formation before Noesis binds the menu, without hooking the shared window host.
/// </summary>
[HarmonyPatch]
internal static class FormationMenus
{
    private static Action<UnitFormation> openEditor;
    private static ManualLogSource log;

    internal static void Install(
        Harmony harmony, Action<UnitFormation> open, ManualLogSource logger)
    {
        openEditor = open;
        log = logger;
        harmony.PatchAll(typeof(FormationMenus));
    }

    internal static void Uninstall(Harmony harmony)
    {
        harmony.UnpatchSelf();
        openEditor = null;
        log = null;
    }

    // MainGameViewModel.OpenContextMenuCommand passes the right-clicked group directly.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(UnitFormation), nameof(UnitFormation.GetContextMenuItems))]
    private static void FormationMenu(UnitFormation __instance, MenuItems __result)
    {
        TryRedirectEditor(__result, __instance);
    }

    // ObjectBaseViewModel puts Edit Formation one level deeper in the Formation submenu.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ObjectBaseViewModel), nameof(ObjectBaseViewModel.GetContextMenuItems))]
    private static void ShipMenu(ObjectBaseViewModel __instance, MenuItems __result)
    {
        ObjectBase ship = __instance._objectBase;
        if (ship != null && ship is Vessel)
        {
            TryRedirectEditor(__result, ship.Formation, ship);
        }
    }

    private static void TryRedirectEditor(
        MenuItems menu, UnitFormation formation, ObjectBase ship = null)
    {
        try
        {
            if (menu == null || !FormationSnapshot.CanOpen(formation))
            {
                return;
            }

            if (ship != null && !CanOpenFromShip(ship, formation))
            {
                return;
            }

            MenuItems target = ship == null ? menu : FindEntry(menu, "Formation")?.Items;
            ContextMenuItem editor = FindEntry(target, "EditFormation");
            if (editor?.Command is not DelegateCommand || editor.Items != null)
            {
                return;
            }

            // Keep the localized item and the ship's live InFormation enabled binding.
            editor.Command = new DelegateCommand(_ => OpenFromMenu(formation, ship));
        }
        catch (Exception exception)
        {
            // A changed menu layout must never prevent Sea Power from opening its menu.
            log?.LogError(exception);
        }
    }

    private static ContextMenuItem FindEntry(MenuItems menu, string key)
    {
        if (menu == null)
        {
            return null;
        }

        // ContextMenuItem retains the translated label, not its localization key.
        string label = Singleton<LanguageResourceHandler>.Instance.getText("ContextMenu", key);

        return menu.FirstOrDefault(item => Equals(item?.Label, label));
    }

    private static bool CanOpenFromShip(ObjectBase ship, UnitFormation formation)
    {
        return FormationSnapshot.CanCommand(ship) &&
            ship.Formation == formation &&
            formation.GetStationForUnit(ship) != null;
    }

    private static void OpenFromMenu(UnitFormation formation, ObjectBase ship)
    {
        try
        {
            // Unity compares destroyed ships equal to null. Only a genuine null denotes
            // the formation menu; reject a ship that disappeared while its menu was open.
            if (ship is not null && !CanOpenFromShip(ship, formation))
            {
                return;
            }

            openEditor?.Invoke(formation);
        }
        catch (Exception exception)
        {
            log?.LogError(exception);
        }
    }
}
