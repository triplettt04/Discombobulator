using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class UnceasingTopSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<UnceasingTop>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(0)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var handCards = PileType.Hand.GetPile(Owner).Cards;
        await CardCmd.DiscardAndDraw(choiceContext, handCards, handCards.Count + Amount(DynamicVars.Cards));
    }
}
