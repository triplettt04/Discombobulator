using Discombobulator.DiscombobulatorCode.Commands;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Potions;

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
