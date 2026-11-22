using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class SilkenTressSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SilkenTress>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var enchantment = ModelDb.Enchantment<Glam>();
        var cards = PileType.Hand.GetPile(Owner).Cards.Where(enchantment.CanEnchant).ToList();
        if (cards.Count > 0)
            CardCmd.Enchant<Glam>(Owner.RunState.Rng.CombatCardSelection.NextItem(cards)!, 1);
        return Task.CompletedTask;
    }
}
