using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class WarHammerSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 8,
    currentCooldown: 0,
    relicId: ModelDb.GetId<WarHammer>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        if (Owner.PlayerCombatState == null)
            return Task.CompletedTask;
        
        var cards = Owner.PlayerCombatState.AllCards
            .Where(c => c.Pile?.Type != PileType.Exhaust && c.IsUpgradable)
            .ToList()
            .UnstableShuffle(Owner.RunState.Rng.CombatCardSelection)
            .Take(Amount(DynamicVars.Cards))
            .ToList();

        UpgradeWithPreview(cards);
        foreach (var card in cards)
        {
            if (card.DeckVersion is { IsUpgradable: true } deckCard)
                CardCmd.Upgrade(deckCard, CardPreviewStyle.None);
        }
        return Task.CompletedTask;
    }
}
