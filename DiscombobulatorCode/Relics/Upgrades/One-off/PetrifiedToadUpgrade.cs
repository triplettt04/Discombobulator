using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Procures 2 Potion-Shaped Rocks at the start of each combat instead of 1. </summary>
public class PetrifiedToadUpgrade : CustomRelicUpgrade<PetrifiedToad>
{
    public const string PotionsKey = "Potions";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(PotionsKey, 1)];

    protected override void Apply(PetrifiedToad relic, int newLevel) => relic.DynamicVars[PotionsKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(PetrifiedToad), nameof(PetrifiedToad.BeforeCombatStartLate))]
    internal static class Patch
    {
        private static void Postfix(PetrifiedToad __instance, ref Task __result)
        {
            int potions = IntValue(__instance, PotionsKey, 1);
            if (potions <= 1)
                return;
            __result = UpgradePatching.Then(__result, async () =>
            {
                for (int i = 1; i < potions; i++)
                    await PotionCmd.TryToProcure<PotionShapedRock>(__instance.Owner);
            });
        }
    }
}
