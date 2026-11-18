using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class HappyFlowerSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<HappyFlower>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PlayerCmd.GainEnergy(1, Owner);
    }
}