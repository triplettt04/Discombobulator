using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class BiiigHugSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<BiiigHug>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var hand = PileType.Hand.GetPile(Owner).Cards;
        if (hand.Count > 0)
        {
            var cards = await CardSelectCmd.FromHand(
                choiceContext,
                Owner,
                new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, hand.Count),
                null,
                this);
            foreach (var card in cards.ToList())
                await CardCmd.Exhaust(choiceContext, card);
        }
        await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard<Soot>(Owner), PileType.Hand, Owner);
    }
}
