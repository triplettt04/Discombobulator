using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Reduces attack damage taken by 35% instead of 25%. </summary>
public class ConductorsBatonUpgrade : CustomRelicUpgrade<ConductorsBaton>
{
    public const string ReductionKey = "DamageReduction";
    private const int BaseReduction = 25;
    private const string PowerDecreaseKey = "DamageDecrease";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(ReductionKey, BaseReduction)];

    protected override void Apply(ConductorsBaton relic, int newLevel) => relic.DynamicVars[ReductionKey].UpgradeValueBy(10);

    /// <summary> Once the relic has applied its power, sets the power's damage multiplier to the upgraded value. </summary>
    [HarmonyPatch(typeof(ConductorsBaton), nameof(ConductorsBaton.AfterCardPlayed))]
    internal static class Patch
    {
        private static void Postfix(ConductorsBaton __instance, ref Task __result)
        {
            decimal reduction = Value(__instance, ReductionKey, BaseReduction);
            if (reduction == BaseReduction)
                return;

            var creature = __instance.Owner.Creature;
            __result = UpgradePatching.Then(__result, () =>
            {
                if (creature.GetPower<ConductorsBatonPower>() is { } power)
                    power.DynamicVars[PowerDecreaseKey].BaseValue = 1m - reduction / 100m;
                return Task.CompletedTask;
            });
        }
    }
}
