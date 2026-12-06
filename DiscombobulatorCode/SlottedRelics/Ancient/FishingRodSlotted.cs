using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class FishingRodSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FishingRod>()
)
{
    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var cards = UpgradeLevel > 0 ? Owner.PlayerCombatState?.AllCards : PileType.Hand.GetPile(Owner).Cards;

        if (cards == null)
            return Task.CompletedTask;
        
        foreach (var card in cards.Where(c => c.IsUpgradable))
            CardCmd.Upgrade(card);
        
        return Task.CompletedTask;
    }
}
