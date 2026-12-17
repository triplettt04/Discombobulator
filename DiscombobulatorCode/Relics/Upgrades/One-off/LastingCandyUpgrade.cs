using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The extra Power added to card rewards comes Upgraded. </summary>
public class LastingCandyUpgrade : UpgradedFlagUpgrade<LastingCandy>
{
    [HarmonyPatch(typeof(LastingCandy), nameof(LastingCandy.TryModifyCardRewardOptions))]
    internal static class Patch
    {
        private static void Postfix(LastingCandy __instance, List<CardCreationResult> rewardOptions, bool __result)
        {
            // The relic already credited itself for the card it added (always the last option).
            if (__result && IsUpgraded(__instance) && rewardOptions.LastOrDefault() is { } added)
                UpgradedRewards.Upgrade(added, __instance, credit: false);
        }
    }
}
