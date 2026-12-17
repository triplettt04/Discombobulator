using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The first card Block each combat is tripled instead of doubled. </summary>
public class VambraceUpgrade : CustomRelicUpgrade<Vambrace>
{
    public const string MultiplierKey = "Multiplier";
    private const decimal BaseMultiplier = 2m;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(MultiplierKey, BaseMultiplier)];

    protected override void Apply(Vambrace relic, int newLevel) => relic.DynamicVars[MultiplierKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(Vambrace), nameof(Vambrace.ModifyBlockMultiplicative))]
    internal static class Patch
    {
        private static void Postfix(Vambrace __instance, ref decimal __result)
        {
            if (__result == BaseMultiplier)
                __result = Value(__instance, MultiplierKey, BaseMultiplier);
        }
    }
}
