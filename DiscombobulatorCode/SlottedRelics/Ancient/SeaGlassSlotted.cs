using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class SeaGlassSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SeaGlass>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var options = Owner.UnlockState.CharacterCardPools.Where(p => p != Owner.Character.CardPool)
            .ToList()
            .UnstableShuffle(Owner.RunState.Rng.CombatCardGeneration)
            .Take(3)
            .Select(p => CardFactory.GetDistinctForCombat(Owner, p.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint), 1, Owner.RunState.Rng.CombatCardGeneration).FirstOrDefault())
            .OfType<CardModel>()
            .ToList();
        if (options.Count == 0)
            return;
        var card = await CardSelectCmd.FromChooseACardScreen(choiceContext, options, Owner, false);
        if (card != null)
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}
