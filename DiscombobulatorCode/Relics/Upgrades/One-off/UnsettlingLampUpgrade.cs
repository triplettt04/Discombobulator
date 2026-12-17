using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The first Debuffing card each combat has its Debuffs tripled instead of doubled. </summary>
public class UnsettlingLampUpgrade : CustomRelicUpgrade<UnsettlingLamp>
{
    public const string MultiplierKey = "Multiplier";
    private const decimal BaseMultiplier = 2m;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(MultiplierKey, BaseMultiplier)];

    protected override void Apply(UnsettlingLamp relic, int newLevel) => relic.DynamicVars[MultiplierKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(UnsettlingLamp), nameof(UnsettlingLamp.ModifyPowerAmountGivenMultiplicative))]
    internal static class Patch
    {
        private static void Postfix(UnsettlingLamp __instance, ref decimal __result)
        {
            if (__result == BaseMultiplier)
                __result = Value(__instance, MultiplierKey, BaseMultiplier);
        }
    }
}
