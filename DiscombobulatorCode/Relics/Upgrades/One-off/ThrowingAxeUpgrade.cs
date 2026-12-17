using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The first card each combat is played 2 extra times. </summary>
public class ThrowingAxeUpgrade : CustomRelicUpgrade<ThrowingAxe>
{
    public const string PlaysKey = "Plays";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(PlaysKey, 1)];

    protected override void Apply(ThrowingAxe relic, int newLevel) => relic.DynamicVars[PlaysKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(ThrowingAxe), nameof(ThrowingAxe.ModifyCardPlayCount))]
    internal static class Patch
    {
        private static void Postfix(ThrowingAxe __instance, int playCount, ref int __result)
        {
            if (__result != playCount)
                __result = playCount + IntValue(__instance, PlaysKey, 1);
        }
    }
}
