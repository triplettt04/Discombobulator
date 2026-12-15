using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class BiiigHugSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<BiiigHug>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(0)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var hand = PileType.Hand.GetPile(Owner).Cards;
        var exhausted = 0;
        if (hand.Count > 0)
        {
            var cards = (await CardSelectCmd.FromHand(
                choiceContext,
                Owner,
                new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, hand.Count),
                null,
                this)).ToList();
            foreach (var card in cards)
                await CardCmd.Exhaust(choiceContext, card);
            exhausted = cards.Count;
        }
        await CardPileCmd.Draw(choiceContext, Amount(DynamicVars.Cards) + exhausted, Owner);

        // Only cards still in play: AllCards would also include the Exhaust and Play piles.
        var soot = Owner.RunState.Rng.CombatCardSelection.NextItem(
            new[] { PileType.Hand, PileType.Draw, PileType.Discard }
                .SelectMany(p => p.GetPile(Owner).Cards)
                .Where(c => c is Soot));

        if (soot == null)
            return;

        await CardCmd.Exhaust(choiceContext, soot);
    }
}
