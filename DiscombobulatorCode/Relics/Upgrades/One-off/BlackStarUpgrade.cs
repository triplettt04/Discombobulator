using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The extra Relic from Elites comes Upgraded (when that relic has an upgrade). </summary>
public class BlackStarUpgrade : UpgradedFlagUpgrade<BlackStar>
{
    [HarmonyPatch(typeof(BlackStar), nameof(BlackStar.TryModifyRewards))]
    internal static class Patch
    {
        private static void Postfix(BlackStar __instance, List<Reward> rewards, bool __result)
        {
            if (__result && IsUpgraded(__instance) && rewards.LastOrDefault() is RelicReward reward)
                UpgradedRewards.UpgradeWhenPopulated(reward);
        }
    }
}
