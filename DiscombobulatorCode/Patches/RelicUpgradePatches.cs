using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Upgrades;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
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

/// <summary>
/// Adds a <see cref="CustomRelicUpgrade"/>'s <see cref="CustomRelicUpgrade.ExtraVars"/> when the relic's DynamicVarSet is first
/// built (DynamicVarSet has no Add). Clones copy them, and loaded relics rebuild them before the upgrade re-syncs.
/// </summary>
[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.DynamicVars), MethodType.Getter)]
public static class RelicUpgradeExtraVarsPatch
{
    private static readonly AccessTools.FieldRef<RelicModel, DynamicVarSet?> DynamicVarsField =
        AccessTools.FieldRefAccess<RelicModel, DynamicVarSet?>("_dynamicVars");

    private static readonly Func<RelicModel, IEnumerable<DynamicVar>> CanonicalVars =
        AccessTools.MethodDelegate<Func<RelicModel, IEnumerable<DynamicVar>>>(
            AccessTools.PropertyGetter(typeof(RelicModel), "CanonicalVars"));

    [HarmonyPrefix]
    public static void Prefix(RelicModel __instance)
    {
        if (DynamicVarsField(__instance) != null || RelicUpgradeRegistry.For(__instance.Id) is not { } upgrade)
            return;

        var extra = upgrade.ExtraVars.ToList();
        if (extra.Count == 0)
            return;

        var vars = new DynamicVarSet(CanonicalVars(__instance).Concat(extra));
        vars.InitializeWithOwner(__instance);
        DynamicVarsField(__instance) = vars;
    }
}

/// <summary>
/// While upgraded, a relic with a <see cref="CustomRelicUpgrade"/> uses "&lt;RELIC_ID&gt;.upgradedDescription" from the
/// relics table if it exists. DynamicDescription and EventDescription (when there's no event text) build on this.
/// </summary>
[HarmonyPatch(typeof(RelicModel), "Description", MethodType.Getter)]
public static class RelicUpgradeDescriptionPatch
{
    [HarmonyPostfix]
    public static void Postfix(RelicModel __instance, ref LocString __result)
    {
        if (!__instance.IsMutable || RelicUpgrades.GetLevel(__instance) <= 0 ||
            RelicUpgradeRegistry.For(__instance.Id) is not { UseUpgradedDescription: true })
            return;

        if (LocString.GetIfExists("relics", __instance.Id.Entry + CustomRelicUpgrade.UpgradedDescriptionSuffix) is { } upgraded)
            __result = upgraded;
    }
}

/// <summary>
/// While upgraded, adds <see cref="CustomRelicUpgrade.UpgradedLine"/> on a new line under the relic's description,
/// formatted with the same values, so the base text itself never needs copying. Then a line for the one-time upgrade
/// effects that have run (<see cref="RelicUpgrades.AppliedEffectLine"/>).
/// </summary>
[HarmonyPatch]
public static class RelicUpgradedLinePatch
{
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.PropertyGetter(typeof(RelicModel), nameof(RelicModel.DynamicDescription)),
        AccessTools.PropertyGetter(typeof(RelicModel), nameof(RelicModel.DynamicEventDescription)),
    ];

    [HarmonyPostfix]
    public static void Postfix(RelicModel __instance, ref LocString __result)
    {
        if (!__instance.IsMutable || RelicUpgrades.GetLevel(__instance) <= 0 ||
            RelicUpgradeRegistry.For(__instance.Id) is not { } upgrade)
            return;

        if (upgrade.UpgradedLine(__instance) is { } line)
        {
            line.AddVariablesFrom(__result);
            __result = WithLine(__result, line);
        }

        // The one-time effects it has had, so the relic still says what its upgrades did.
        if (RelicUpgrades.AppliedEffectLine(__instance) is { } applied)
            __result = WithLine(__result, applied);
    }

    private static LocString WithLine(LocString description, LocString line)
    {
        var combined = new LocString("static_hover_tips", "DISCOMBOBULATOR-UPGRADE_EFFECT.descriptionWithLine");
        combined.Add("Description", description);
        combined.Add("Line", line);
        return combined;
    }
}
