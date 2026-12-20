using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// One upgrade that Upgrades specific cards you own (the ones the relic gave you, say). The relic flashes when it
/// Upgrades any, and its "upgradeEffect" text only shows while there's something to Upgrade.
/// </summary>
public abstract class OwnedCardsUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    /// <summary> The cards to Upgrade; only those that can still be Upgraded are used. </summary>
    protected abstract IEnumerable<CardModel> Candidates(TRelic relic);

    private List<CardModel> Upgradable(TRelic relic) => Candidates(relic).Where(c => c.IsUpgradable).ToList();

    protected override LocString? UpgradeEffectText(TRelic relic) =>
        Upgradable(relic).Count > 0 ? base.UpgradeEffectText(relic) : null;

    protected override LocString? AppliedEffectText(TRelic relic) => base.UpgradeEffectText(relic);

    protected override Task OnUpgraded(TRelic relic, int newLevel)
    {
        var cards = Upgradable(relic);
        if (cards.Count > 0)
        {
            relic.Flash();
            CardCmd.Upgrade(cards, CardPreviewStyle.HorizontalLayout);
        }
        return Task.CompletedTask;
    }

    /// <summary> Your Deck, plus your cards in combat while one is in progress. </summary>
    protected static IEnumerable<CardModel> DeckAndCombatCards(Player owner)
    {
        IEnumerable<CardModel> cards = PileType.Deck.GetPile(owner).Cards;
        return CombatManager.Instance.IsInProgress ? cards.Concat(owner.PlayerCombatState.AllCards) : cards;
    }
}
