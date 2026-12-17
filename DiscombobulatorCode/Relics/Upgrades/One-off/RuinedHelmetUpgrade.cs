using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The first Strength gained each combat is tripled instead of doubled. </summary>
public class RuinedHelmetUpgrade : CustomRelicUpgrade<RuinedHelmet>
{
    public const string MultiplierKey = "Multiplier";
    private const decimal BaseMultiplier = 2m;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(MultiplierKey, BaseMultiplier)];

    protected override void Apply(RuinedHelmet relic, int newLevel) => relic.DynamicVars[MultiplierKey].UpgradeValueBy(1);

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
