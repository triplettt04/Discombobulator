using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class SeaGlassSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SeaGlass>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new OptionsVar(3), new PicksVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var options = Owner.UnlockState.CharacterCardPools.Where(p => p != Owner.Character.CardPool)
            .ToList()
            .UnstableShuffle(Owner.RunState.Rng.CombatCardGeneration)
            .Take(Amount(DynamicVars.Options()))
            .Select(p => CardFactory.GetDistinctForCombat(
                Owner, 
                p.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
                    .Where(c => c.Rarity != CardRarity.Token), 
                1, 
                Owner.RunState.Rng.CombatCardGeneration).FirstOrDefault())
            .OfType<CardModel>()
            .ToList();
        if (options.Count == 0)
            return;
        foreach (var card in await ChooseCards(choiceContext, options, false))
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}
