using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class ChandelierSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 5,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Chandelier>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PlayerCmd.GainEnergy(3, Owner);
    }
}
