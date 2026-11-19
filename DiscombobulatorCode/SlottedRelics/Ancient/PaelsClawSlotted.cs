using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class PaelsClawSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<PaelsClaw>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await TransferCmd.Transfer(null, 2, TransferKind.Block, choiceContext, Owner, this, true);
    }
}
