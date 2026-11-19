using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class ChosenCheeseSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 10,
    currentCooldown: 0,
    relicId: ModelDb.GetId<ChosenCheese>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.GainMaxHp(Owner.Creature, 2);
    }
}
