using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// DynamicVars aren't saved, only the level (a SavedSpireField filled during FromSerializable). Re-apply the
/// upgrades to the fresh instance. Covers loading a run and the multiplayer player re-sync.
/// </summary>
[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.FromSerializable))]
public static class RelicUpgradeLoadPatch
{
    [HarmonyPostfix]
    public static void Postfix(RelicModel __result) => RelicUpgrades.Sync(__result);
}

/// <summary> A relic that replaces another (Touch of Orobas, Sword of Stone, Evolve) keeps its upgrade level. </summary>
[HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Replace))]
public static class RelicUpgradeReplacePatch
{
    [HarmonyPrefix]
    public static void Prefix(RelicModel original, RelicModel replace) =>
        RelicUpgrades.TransferLevel(original, replace);
}

/// <summary> Upgraded relics show as "Name+", the same way the game wraps Wax relic titles. </summary>
[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.Title), MethodType.Getter)]
public static class RelicUpgradeTitlePatch
{
    public const string UpgradedTitleKey = "DISCOMBOBULATOR-UPGRADED_TITLE";

    [HarmonyPostfix]
    public static void Postfix(RelicModel __instance, ref LocString __result)
    {
        if (RelicUpgrades.ShowsUpgraded(__instance))
            __result = Upgraded(__result);
    }

    public static LocString Upgraded(LocString title)
    {
        var upgraded = new LocString(DiscombobulatorSlottedRelic.LocTable, UpgradedTitleKey);
        upgraded.Add("Title", title);
        return upgraded;
    }
}
