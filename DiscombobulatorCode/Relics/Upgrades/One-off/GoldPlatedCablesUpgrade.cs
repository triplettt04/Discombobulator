using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The rightmost Orb triggers its passive 2 additional times. </summary>
public class GoldPlatedCablesUpgrade : CustomRelicUpgrade<GoldPlatedCables>
{
    public const string TriggersKey = "Triggers";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(TriggersKey, 1)];

    protected override void Apply(GoldPlatedCables relic, int newLevel) => relic.DynamicVars[TriggersKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(GoldPlatedCables), nameof(GoldPlatedCables.ModifyOrbPassiveTriggerCounts))]
    internal static class Patch
    {
        private static void Postfix(GoldPlatedCables __instance, int triggerCount, ref int __result)
        {
            if (__result != triggerCount)
                __result = triggerCount + IntValue(__instance, TriggersKey, 1);
        }
    }
}
