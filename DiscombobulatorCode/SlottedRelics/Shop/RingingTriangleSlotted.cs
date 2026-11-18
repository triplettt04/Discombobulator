using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class RingingTriangleSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<RingingTriangle>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PowerCmd.Apply<RetainHandPower>(choiceContext, Owner.Creature, 1, Owner.Creature, null);
    }
}
