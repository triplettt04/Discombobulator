using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class MealTicketSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 6,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MealTicket>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = Owner.RunState.MapPointHistory.SelectMany(a => a).Count(e => e.MapPointType == MapPointType.Shop);
        if (count == 0)
            return;
        await CreatureCmd.Heal(Owner.Creature, 5 * count, true);
    }
}
