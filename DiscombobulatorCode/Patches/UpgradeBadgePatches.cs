using Discombobulator.DiscombobulatorCode.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary> Every relic icon gets its "+" when it loads its model. </summary>
[HarmonyPatch(typeof(NRelic), "Reload")]
public static class RelicUpgradeBadgePatch
{
    [HarmonyPostfix]
    public static void Postfix(NRelic __instance)
    {
        if (__instance.IsNodeReady())
            UpgradeBadge.Refresh(__instance);
    }
}

/// <summary>
/// Slotted relics get theirs whenever the orb updates, including outside combat (the orb's _Ready calls this).
/// Runs for every orb, so the "+" goes away if the slot's contents change.
/// </summary>
[HarmonyPatch(typeof(NOrb), nameof(NOrb.UpdateVisuals))]
public static class SlottedRelicUpgradeBadgePatch
{
    [HarmonyPostfix]
    public static void Postfix(NOrb __instance) => UpgradeBadge.Refresh(__instance);
}
