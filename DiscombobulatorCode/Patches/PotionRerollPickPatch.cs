using Discombobulator.DiscombobulatorCode.Commands;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// While a potion Reroll pick is open, clicking (or confirming) a potion in the belt picks it instead of opening
/// the use/discard popup. Non-candidate potions do nothing until the pick is made.
/// </summary>
[HarmonyPatch(typeof(NPotionHolder), "OnRelease")]
public static class PotionRerollPickReleasePatch
{
    [HarmonyPrefix]
    public static bool Prefix(NPotionHolder __instance)
    {
        if (!PotionRerollCmd.HandleHolderRelease(__instance))
            return true;

        __instance.GetViewport()?.SetInputAsHandled();
        return false;
    }
}

[HarmonyPatch(typeof(NPotionHolder), "OnPress")]
public static class PotionRerollPickPressPatch
{
    [HarmonyPrefix]
    public static bool Prefix(NPotionHolder __instance)
    {
        if (!PotionRerollCmd.IsPicking)
            return true;

        __instance.GetViewport()?.SetInputAsHandled();
        return false;
    }
}

/// <summary>
/// The potion shortcut toggles between the belt and the room's default control. During a belt pick that default is
/// the belt itself (see SiphonPickFocusPatch), so send focus to the hand directly to keep the toggle working.
/// </summary>
[HarmonyPatch(typeof(NPotionContainer), "OnPotionShortcutPressed")]
public static class PotionRerollPickShortcutPatch
{
    [HarmonyPrefix]
    public static bool Prefix(NPotionContainer __instance)
    {
        if (PotionRerollCmd.PickFocusedControl == null || NCombatRoom.Instance is not { } room)
            return true;
        if (__instance.GetViewport()?.GuiGetFocusOwner() is not { } focused ||
            NRun.Instance?.GlobalUi?.TopBar?.IsAncestorOf(focused) != true)
            return true;

        room.Ui.Hand.CardHolderContainer.TryGrabFocus();
        return false;
    }
}
