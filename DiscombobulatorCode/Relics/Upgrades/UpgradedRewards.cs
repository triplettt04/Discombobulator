using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// "…comes Upgraded" for relics whose reward isn't made inside one hook call (card rewards, relic rewards).
/// Adds the "Upgraded" var (0, +1 per level) for text like <c>{Upgraded:cond:&gt;0?[gold]Upgraded[/gold] |}</c>;
/// the relic's own patch decides what to upgrade, usually through <see cref="UpgradedRewards"/>.
/// </summary>
public abstract class UpgradedFlagUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(IUpgradedCardUpgrade.UpgradedKey, 0)];

    protected override void Apply(TRelic relic, int newLevel) =>
        relic.DynamicVars[IUpgradedCardUpgrade.UpgradedKey].UpgradeValueBy(1);

    public static bool IsUpgraded(RelicModel relic) => Value(relic, IUpgradedCardUpgrade.UpgradedKey, 0) > 0;
}

/// <summary> Upgrades the cards or relic offered by a reward. </summary>
public static class UpgradedRewards
{
    private static readonly AccessTools.FieldRef<CardReward, List<CardCreationResult>> RewardCards =
        AccessTools.FieldRefAccess<CardReward, List<CardCreationResult>>("_cards");

    private static readonly ConditionalWeakTable<RelicReward, object> RelicRewardsToUpgrade = new();

    /// <summary> Upgrades every card this reward offers, each time it rolls them (including rerolls). </summary>
    public static void UpgradeCardsOf(CardReward reward, RelicModel source) =>
        reward.AfterGenerated += () =>
        {
            foreach (CardCreationResult result in RewardCards(reward))
                Upgrade(result, source);
        };

    /// <summary>
    /// Swaps an offered card for an Upgraded copy, as Lava Lamp does. <paramref name="credit"/> lists the relic as
    /// a modifier; leave it off when the relic already credited itself for this card.
    /// </summary>
    public static bool Upgrade(CardCreationResult result, RelicModel source, bool credit = true)
    {
        CardModel card = result.Card;
        if (!card.IsUpgradable)
            return false;

        CardModel upgraded = source.Owner.RunState.CloneCard(card);
        CardCmd.Upgrade(upgraded, CardPreviewStyle.None);
        if (credit)
            result.ModifyCard(upgraded, source);
        else
            result.ModifyCard(upgraded);
        return true;
    }

    /// <summary> Upgrades the relic this reward rolls, once it's rolled. </summary>
    public static void UpgradeWhenPopulated(RelicReward reward) => RelicRewardsToUpgrade.AddOrUpdate(reward, new object());

    /// <summary>
    /// Upgrades a relic that isn't owned yet (no analytics, since it has no owner). Its one-time upgrade effect is
    /// queued, and runs right after it's obtained (see RelicUpgradeEffectPatches.ObtainPatch).
    /// </summary>
    public static void UpgradeUnowned(RelicModel relic)
    {
        if (!RelicUpgrades.CanUpgrade(relic))
            return;
        RelicUpgrades.SetLevel(relic, RelicUpgrades.GetLevel(relic) + 1);
        if (RelicUpgradeRegistry.For(relic.Id) != null)
            SlottedRelics.SlottedRelicsSpire.PendingUpgradeEffects[relic]++;
    }

    [HarmonyPatch(typeof(RelicReward), nameof(RelicReward.Populate))]
    internal static class RelicRewardPatch
    {
        private static void Postfix(RelicReward __instance)
        {
            if (__instance.Relic is { } relic && RelicRewardsToUpgrade.Remove(__instance))
                UpgradeUnowned(relic);
        }
    }
}
