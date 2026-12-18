using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Vulnerable enemies take 100% more damage instead of 75%. </summary>
public class PaperPhrogUpgrade() : ExtraVarUpgrade<PaperPhrog>(VulnerablePercentKey, BaseVulnerablePercent, 25)
{
    public const string VulnerablePercentKey = "VulnerablePercent";
    private const int BaseVulnerablePercent = 75;
    private const decimal BaseEffect = 0.25m;

    [HarmonyPatch(typeof(PaperPhrog), nameof(PaperPhrog.ModifyVulnerableMultiplier))]
    internal static class Patch
    {
        private static void Postfix(PaperPhrog __instance, decimal amount, ref decimal __result)
        {
            if (__result != amount)
                __result = amount + (BaseEffect + (Value(__instance, VulnerablePercentKey, BaseVulnerablePercent) - BaseVulnerablePercent) / 100m);
        }
    }
}
