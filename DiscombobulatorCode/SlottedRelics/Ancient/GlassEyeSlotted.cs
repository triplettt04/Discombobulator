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

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class GlassEyeSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<GlassEye>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PicksVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var options = new[] { CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare }
            .Select(r => CardFactory.GetDistinctForCombat(Owner, Owner.Character.CardPool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint).Where(c => c.Rarity == r), 1, Owner.RunState.Rng.CombatCardGeneration).FirstOrDefault())
            .OfType<CardModel>()
            .ToList();
        if (options.Count == 0)
            return;
        foreach (var card in await ChooseCards(choiceContext, options, false))
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}
