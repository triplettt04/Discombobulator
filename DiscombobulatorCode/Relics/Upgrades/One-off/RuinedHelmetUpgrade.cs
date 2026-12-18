using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The first Strength gained each combat is tripled instead of doubled. </summary>
public class RuinedHelmetUpgrade() : ExtraVarUpgrade<RuinedHelmet>(MultiplierKey, BaseMultiplier, 1)
{
    public const string MultiplierKey = "Multiplier";
    private const decimal BaseMultiplier = 2m;

    [HarmonyPatch(typeof(RuinedHelmet), nameof(RuinedHelmet.TryModifyPowerAmountReceived))]
    internal static class Patch
    {
        private static void Postfix(RuinedHelmet __instance, bool __result, decimal amount, ref decimal modifiedAmount)
        {
            if (__result)
                modifiedAmount = amount * Value(__instance, MultiplierKey, BaseMultiplier);
        }
    }
}
