using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class NeowsTormentSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<NeowsTorment>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var cards = PileType.Discard.GetPile(Owner).Cards.ToList();
        if (cards.Count == 0)
            return;
        
        for (int i = 0; i < Amount(DynamicVars.Cards); i++)
        {
            if (cards.Count == 0)
                break;
            
            var card = Owner.RunState.Rng.CombatCardSelection.NextItem(cards);
            if (card == null)
                break;
            
            cards.Remove(card);
            await CardPileCmd.Add(card, PileType.Hand);
        }
        
    }
}
