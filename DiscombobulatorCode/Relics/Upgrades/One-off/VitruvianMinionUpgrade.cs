using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Minion cards deal triple damage and gain triple Block instead of double. </summary>
public class VitruvianMinionUpgrade : CustomRelicUpgrade<VitruvianMinion>
{
    public const string MultiplierKey = "Multiplier";
    private const decimal BaseMultiplier = 2m;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(MultiplierKey, BaseMultiplier)];

    protected override void Apply(VitruvianMinion relic, int newLevel) => relic.DynamicVars[MultiplierKey].UpgradeValueBy(1);

    [HarmonyPatch]
    internal static class Patch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(VitruvianMinion), nameof(VitruvianMinion.ModifyDamageMultiplicative)),
            AccessTools.Method(typeof(VitruvianMinion), nameof(VitruvianMinion.ModifyBlockMultiplicative)),
        ];

        private static void Postfix(VitruvianMinion __instance, ref decimal __result)
        {
            if (__result == BaseMultiplier)
                __result = Value(__instance, MultiplierKey, BaseMultiplier);
        }
    }
}
