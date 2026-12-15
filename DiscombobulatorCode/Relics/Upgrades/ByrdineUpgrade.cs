using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> One upgrade: Upgrades your God Byrd. </summary>
public class ByrdineUpgrade : UpgradedFlagUpgrade<Byrdine>
{
    protected override Task OnUpgraded(Byrdine relic, int newLevel)
    {
        var owner = relic.Owner;
        IEnumerable<CardModel> cards = PileType.Deck.GetPile(owner).Cards;
        if (CombatManager.Instance.IsInProgress)
            cards = cards.Concat(owner.PlayerCombatState.AllCards);
        var godByrds = cards.Where(c => c is GodByrd && c.IsUpgradable).ToList();
        if (godByrds.Count > 0)
        {
            relic.Flash();
            CardCmd.Upgrade(godByrds, CardPreviewStyle.HorizontalLayout);
        }
        return Task.CompletedTask;
    }
}
