using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The extra Rare card reward from Elites offers Upgraded cards. </summary>
public class WhiteStarUpgrade : UpgradedFlagUpgrade<WhiteStar>
{
    [HarmonyPatch(typeof(WhiteStar), nameof(WhiteStar.TryModifyRewards))]
    internal static class Patch
    {
        private static void Postfix(WhiteStar __instance, List<Reward> rewards, bool __result)
        {
            if (__result && IsUpgraded(__instance) && rewards.LastOrDefault() is CardReward reward)
                UpgradedRewards.UpgradeCardsOf(reward, __instance);
        }
    }
}
