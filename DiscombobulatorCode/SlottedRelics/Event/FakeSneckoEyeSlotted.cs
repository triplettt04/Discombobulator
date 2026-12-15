using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class FakeSneckoEyeSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FakeSneckoEye>()
)
{
    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var cards = PileType.Hand.GetPile(Owner).Cards
            .Where(c => !c.Keywords.Contains(CardKeyword.Unplayable)
                        && !c.EnergyCost.CostsX
                        && c.EnergyCost.GetResolved() > 0)
            .ToList();
        if (cards.Count == 0)
            return Task.CompletedTask;

        var min = cards.Min(c => c.EnergyCost.GetResolved());

        var card = Owner.RunState.Rng.CombatCardSelection.NextItem(
            cards.Where(c => c.EnergyCost.GetResolved() == min));
        card?.SetToFreeThisTurn();
        return Task.CompletedTask;
    }
}
