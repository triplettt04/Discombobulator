using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class WhetstoneSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Whetstone>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var cards = PileType.Hand.GetPile(Owner).Cards
            .Where(c => c.Type == CardType.Attack && c.IsUpgradable)
            .ToList()
            .UnstableShuffle(Owner.RunState.Rng.CombatCardSelection)
            .Take(Amount(DynamicVars.Cards));
        foreach (var card in cards)
            CardCmd.Upgrade(card);
        return Task.CompletedTask;
    }
}
