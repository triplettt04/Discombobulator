using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Procures 3 Potions on Rest instead of 2. </summary>
public class TinyMailboxUpgrade : CustomRelicUpgrade<TinyMailbox>
{
    public const string PotionsKey = "Potions";
    private const int BasePotions = 2;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(PotionsKey, BasePotions)];

    protected override void Apply(TinyMailbox relic, int newLevel) => relic.DynamicVars[PotionsKey].UpgradeValueBy(1);

    [HarmonyPatch(typeof(TinyMailbox), nameof(TinyMailbox.TryModifyRestSiteHealRewards))]
    internal static class Patch
    {
        private static void Postfix(TinyMailbox __instance, Player player, List<Reward> rewards, bool __result)
        {
            if (!__result)
                return;
            for (int i = BasePotions; i < IntValue(__instance, PotionsKey, BasePotions); i++)
                rewards.Add(new PotionReward(player));
        }
    }
}
