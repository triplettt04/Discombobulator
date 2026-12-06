using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class BeautifulBraceletSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<BeautifulBracelet>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnchantmentVar<Swift>(2)];

    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var enchantment = ModelDb.Enchantment<Swift>();
        var cards = PileType.Hand.GetPile(Owner).Cards.Where(enchantment.CanEnchant).ToList();
        if (cards.Count > 0)
            CardCmd.Enchant<Swift>(Owner.RunState.Rng.CombatCardSelection.NextItem(cards)!, Amount(DynamicVars.Enchantment<Swift>()));
        return Task.CompletedTask;
    }
}
