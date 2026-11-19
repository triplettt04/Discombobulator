using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class FakeStrikeDummySlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FakeStrikeDummy>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PowerCmd.Apply<StrikeDummyPower>(choiceContext, Owner.Creature, 1, Owner.Creature, null);
    }
}
