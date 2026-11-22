using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class BrilliantScarfSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<BrilliantScarf>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var cards = PileType.Hand.GetPile(Owner).Cards.Where(c => c.CostsEnergyOrStars(true)).ToList();
        if (cards.Count > 0)
            Owner.RunState.Rng.CombatCardSelection.NextItem(cards)!.SetToFreeThisTurn();
        return Task.CompletedTask;
    }
}
