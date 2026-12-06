using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class WhiteStarSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<WhiteStar>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new OptionsVar(3), new PicksVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var rares = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Rarity == CardRarity.Rare);
        var options = CardFactory.GetDistinctForCombat(Owner, rares, Amount(DynamicVars.Options()), Owner.RunState.Rng.CombatCardGeneration).ToList();
        foreach (var card in await ChooseCards(choiceContext, options, false))
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}
