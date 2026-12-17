using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Weak enemies deal 50% less damage to you instead of 40%. </summary>
public class PaperKraneUpgrade : CustomRelicUpgrade<PaperKrane>
{
    public const string WeakPercentKey = "WeakPercent";
    private const int BaseWeakPercent = 40;
    private const decimal BaseEffect = 0.15m;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(WeakPercentKey, BaseWeakPercent)];

    protected override void Apply(PaperKrane relic, int newLevel) => relic.DynamicVars[WeakPercentKey].UpgradeValueBy(10);

    [HarmonyPatch(typeof(PaperKrane), nameof(PaperKrane.ModifyWeakMultiplier))]
    internal static class Patch
    {
        private static void Postfix(PaperKrane __instance, decimal amount, ref decimal __result)
        {
            if (__result != amount)
                __result = amount - (BaseEffect + (Value(__instance, WeakPercentKey, BaseWeakPercent) - BaseWeakPercent) / 100m);
        }
    }
}
