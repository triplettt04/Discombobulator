using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The extra card reward from normal enemies offers Upgraded cards. </summary>
public class PrayerWheelUpgrade : UpgradedFlagUpgrade<PrayerWheel>
{
    [HarmonyPatch(typeof(PrayerWheel), nameof(PrayerWheel.TryModifyRewards))]
    internal static class Patch
    {
        private static void Postfix(PrayerWheel __instance, List<Reward> rewards, bool __result)
        {
            if (__result && IsUpgraded(__instance) && rewards.LastOrDefault() is CardReward reward)
                UpgradedRewards.UpgradeCardsOf(reward, __instance);
        }
    }
}
