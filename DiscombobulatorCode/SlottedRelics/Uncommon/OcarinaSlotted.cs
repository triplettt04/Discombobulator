using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Uncommon;

public class OcarinaSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Ocarina>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var pool = Owner.UnlockState.CharacterCardPools
            .SelectMany(p => p.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint))
            .ToList();
        var cards = new[] { CardTag.Wah, CardTag.Cho, CardTag.Ki }
            .Select(tag => CardFactory.GetDistinctForCombat(Owner, pool.Where(c => c.Tags.Contains(tag)), 1, Owner.RunState.Rng.CombatCardGeneration).FirstOrDefault())
            .OfType<CardModel>()
            .ToList();
        if (cards.Count == 0)
            return;
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[MaxCooldownKey].UpgradeValueBy(-1);
    }
}
