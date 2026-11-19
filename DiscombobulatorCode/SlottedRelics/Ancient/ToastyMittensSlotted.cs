using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class ToastyMittensSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<ToastyMittens>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var card = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1),
            null,
            this))
            .FirstOrDefault();
        if (card != null)
            await CardCmd.Exhaust(choiceContext, card);
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, 1, Owner.Creature, null);
    }
}
