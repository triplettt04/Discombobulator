using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

public class TrashDisposalSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<TrashDisposal>()
)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];
    
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        if (Owner.PlayerCombatState == null)
            return;
        
        var cards = Owner.PlayerCombatState.AllCards.Where(TransferCmd.HasZeroAttackOrBlock);

        foreach (var card in cards)
            await CardCmd.Exhaust(choiceContext, card);
    }
}