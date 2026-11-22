using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class DustyTomeSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 8,
    currentCooldown: 0,
    relicId: ModelDb.GetId<DustyTome>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var options = Owner.UnlockState.CharacterCardPools
            .SelectMany(p => p.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint))
            .Where(c => c.Rarity == CardRarity.Ancient &&
                        c.CanBeGeneratedInCombat &&
                        c.IsAllowedInRun(Owner.RunState) &&
                        !ArchaicTooth.TranscendenceCards.Contains(c))
            .ToList();
        var canonical = Owner.RunState.Rng.CombatCardGeneration.NextItem(options);
        if (canonical == null)
            return;
        await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard(canonical, Owner), PileType.Hand, Owner);
    }
}
