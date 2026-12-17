using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary>
/// Heals at the start of the next 2 Boss combats instead of the next one. Heals used are counted in
/// <see cref="SlottedRelicsSpire.RelicUses"/>; the relic's own WasUsed marks it spent once they're all used.
/// </summary>
public class BathRobesUpgrade : CustomRelicUpgrade<BathRobes>
{
    public const string UsesKey = "Uses";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(UsesKey, 1)];

    protected override void Apply(BathRobes relic, int newLevel) => relic.DynamicVars[UsesKey].UpgradeValueBy(1);

    /// <summary> Upgrading a spent Bath Robes counts its one heal and brings it back for the rest. </summary>
    protected override Task OnUpgraded(BathRobes relic, int newLevel)
    {
        if (relic.WasUsed)
        {
            SlottedRelicsSpire.RelicUses[relic] = Math.Max(SlottedRelicsSpire.RelicUses[relic], 1);
            RestoreIfUsesLeft(relic);
        }
        return Task.CompletedTask;
    }

    private static void RestoreIfUsesLeft(BathRobes relic)
    {
        if (SlottedRelicsSpire.RelicUses[relic] >= IntValue(relic, UsesKey, 1))
            return;
        relic.WasUsed = false;
        relic.Status = RelicStatus.Normal;
    }

    /// <summary> After the base hook heals (and marks the relic used), counts the heal and un-uses it if heals are left. </summary>
    [HarmonyPatch(typeof(BathRobes), nameof(BathRobes.BeforeCombatStart))]
    internal static class Patch
    {
        private static void Prefix(BathRobes __instance, out bool __state) => __state = __instance.WasUsed;

        private static void Postfix(BathRobes __instance, bool __state, ref Task __result)
        {
            if (__state || IntValue(__instance, UsesKey, 1) <= 1)
                return;
            __result = UpgradePatching.Then(__result, () =>
            {
                if (__instance.WasUsed)
                {
                    SlottedRelicsSpire.RelicUses[__instance]++;
                    RestoreIfUsesLeft(__instance);
                }
                return Task.CompletedTask;
            });
        }
    }
}
