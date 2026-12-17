using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Multi-hit Attacks hit 2 additional times. </summary>
public class ThumbscrewUpgrade : CustomRelicUpgrade<Thumbscrew>
{
    public const string HitsKey = "Hits";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(HitsKey, 1)];

    protected override void Apply(Thumbscrew relic, int newLevel) => relic.DynamicVars[HitsKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(Thumbscrew), nameof(Thumbscrew.ModifyAttackHitCount))]
    internal static class Patch
    {
        private static void Postfix(Thumbscrew __instance, int hitCount, ref int __result)
        {
            if (__result != hitCount)
                __result = hitCount + IntValue(__instance, HitsKey, 1);
        }
    }
}
