using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class SignetRingSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 6,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SignetRing>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PlayerCmd.GainGold(88, Owner);
    }
}
