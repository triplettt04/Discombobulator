using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class SneckoEyeSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SneckoEye>()
)
{
    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var cards = PileType.Hand.GetPile(Owner).Cards
            .Where(c => !c.Keywords.Contains(CardKeyword.Unplayable) && !c.EnergyCost.CostsX)
            .ToList();
        if (cards.Count == 0)
            return Task.CompletedTask;

        var max = cards.Max(c => c.EnergyCost.GetResolved());
        if (max <= 0)
            return Task.CompletedTask;

        var card = Owner.RunState.Rng.CombatCardSelection.NextItem(
            cards.Where(c => c.EnergyCost.GetResolved() == max));
        card?.SetToFreeThisTurn();
        return Task.CompletedTask;
    }
}
