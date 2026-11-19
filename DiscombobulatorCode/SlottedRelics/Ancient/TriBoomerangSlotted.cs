using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class TriBoomerangSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<TriBoomerang>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PowerCmd.Apply<PenNibPower>(choiceContext, Owner.Creature, 1, Owner.Creature, null);
    }
}
