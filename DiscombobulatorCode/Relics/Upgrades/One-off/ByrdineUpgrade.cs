using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> One upgrade: Upgrades your God Byrd. </summary>
public class ByrdineUpgrade : OwnedCardsUpgrade<Byrdine>
{
    protected override IEnumerable<CardModel> Candidates(Byrdine relic) =>
        DeckAndCombatCards(relic.Owner).Where(c => c is GodByrd);
}
