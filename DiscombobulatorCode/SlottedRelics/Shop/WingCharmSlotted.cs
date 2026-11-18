using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class WingCharmSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<WingCharm>()
)
{
    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var swift = ModelDb.Enchantment<Swift>();
        var cards = PileType.Hand.GetPile(Owner).Cards.Where(swift.CanEnchant).ToList();
        if (cards.Count > 0)
            CardCmd.Enchant<Swift>(Owner.RunState.Rng.CombatCardSelection.NextItem(cards)!, 1);
        return Task.CompletedTask;
    }
}
