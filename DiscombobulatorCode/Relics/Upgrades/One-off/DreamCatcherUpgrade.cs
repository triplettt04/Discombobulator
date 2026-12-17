using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Resting offers 2 card rewards instead of 1. </summary>
public class DreamCatcherUpgrade : CustomRelicUpgrade<DreamCatcher>
{
    public const string RewardsKey = "Rewards";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(RewardsKey, 1)];

    protected override void Apply(DreamCatcher relic, int newLevel) => relic.DynamicVars[RewardsKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(DreamCatcher), nameof(DreamCatcher.TryModifyRestSiteHealRewards))]
    internal static class Patch
    {
        private static void Postfix(DreamCatcher __instance, Player player, List<Reward> rewards, bool __result)
        {
            if (!__result)
                return;
            for (int i = 1; i < IntValue(__instance, RewardsKey, 1); i++)
                rewards.Add(new CardReward(CardCreationOptions.ForRoom(player, RoomType.Monster), 3, player));
        }
    }
}
