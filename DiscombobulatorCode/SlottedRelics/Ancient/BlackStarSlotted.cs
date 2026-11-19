using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class BlackStarSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<BlackStar>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await SiphonCmd.CooldownAll(1, CooldownType.Current, Owner);
    }
}
