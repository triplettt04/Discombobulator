using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class StoneHumidifierSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 10,
    currentCooldown: 0,
    relicId: ModelDb.GetId<StoneHumidifier>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = SlottedRelicRestSiteTally.Count(Owner, RelicId);
        if (count == 0)
            return;
        await CreatureCmd.GainMaxHp(Owner.Creature, count);
    }
}
