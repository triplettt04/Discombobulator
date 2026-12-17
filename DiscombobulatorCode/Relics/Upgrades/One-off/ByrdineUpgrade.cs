using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> One upgrade: Upgrades your God Byrd. </summary>
public class ByrdineUpgrade : UpgradedFlagUpgrade<Byrdine>
{
    private static List<CardModel> UpgradableGodByrds(Byrdine relic)
    {
        var owner = relic.Owner;
        IEnumerable<CardModel> cards = PileType.Deck.GetPile(owner).Cards;
        if (CombatManager.Instance.IsInProgress)
            cards = cards.Concat(owner.PlayerCombatState.AllCards);
        return cards.Where(c => c is GodByrd && c.IsUpgradable).ToList();
    }

    protected override LocString? UpgradeEffectText(Byrdine relic) =>
        UpgradableGodByrds(relic).Count > 0 ? base.UpgradeEffectText(relic) : null;

    protected override Task OnUpgraded(Byrdine relic, int newLevel)
    {
        var godByrds = UpgradableGodByrds(relic);
        if (godByrds.Count > 0)
        {
            relic.Flash();
            CardCmd.Upgrade(godByrds, CardPreviewStyle.HorizontalLayout);
        }
        return Task.CompletedTask;
    }
}
