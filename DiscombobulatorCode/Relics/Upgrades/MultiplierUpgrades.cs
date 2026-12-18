using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

// Relics whose effect doubles something: upgraded, it triples instead. Their hooks return 2 when the effect applies
// (1 otherwise), so one patch swaps that 2 for the "Multiplier" var. Ruined Helmet doubles through an out parameter,
// so it keeps its own patch.

/// <summary> The first Debuffing card each combat has its Debuffs tripled instead of doubled. </summary>
public class UnsettlingLampUpgrade() : ExtraVarUpgrade<UnsettlingLamp>(DoubledToTripled.MultiplierKey, DoubledToTripled.BaseMultiplier, 1);

/// <summary> The first card Block each combat is tripled instead of doubled. </summary>
public class VambraceUpgrade() : ExtraVarUpgrade<Vambrace>(DoubledToTripled.MultiplierKey, DoubledToTripled.BaseMultiplier, 1);

/// <summary> Minion cards deal triple damage and gain triple Block instead of double. </summary>
public class VitruvianMinionUpgrade() : ExtraVarUpgrade<VitruvianMinion>(DoubledToTripled.MultiplierKey, DoubledToTripled.BaseMultiplier, 1);

internal static class DoubledToTripled
{
    public const string MultiplierKey = "Multiplier";
    public const decimal BaseMultiplier = 2m;

    [HarmonyPatch]
    private static class Patch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(UnsettlingLamp), nameof(UnsettlingLamp.ModifyPowerAmountGivenMultiplicative)),
            AccessTools.Method(typeof(Vambrace), nameof(Vambrace.ModifyBlockMultiplicative)),
            AccessTools.Method(typeof(VitruvianMinion), nameof(VitruvianMinion.ModifyDamageMultiplicative)),
            AccessTools.Method(typeof(VitruvianMinion), nameof(VitruvianMinion.ModifyBlockMultiplicative)),
        ];

        private static void Postfix(RelicModel __instance, ref decimal __result)
        {
            if (__result == BaseMultiplier)
                __result = CustomRelicUpgrade.Value(__instance, MultiplierKey, BaseMultiplier);
        }
    }
}
