using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

public class TemptingMirageSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<TemptingMirage>()
)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)
    ];
    
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var rerollCards = PileType.Hand.GetPile(Owner).Cards.Where(RerollCmd.HasReroll).ToList();

        if (rerollCards.Count == 0)
            return;
        
        var card = rerollCards.ElementAt(Owner.RunState.Rng.Niche.NextInt(rerollCards.Count));
        
        card.EnergyCost.SetThisTurnOrUntilPlayed(0);
        TransferCmd.FlashInHand([card]);
    }
}