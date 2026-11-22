using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class FresnelLensSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FresnelLens>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new TransferVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await TransferCmd.Transfer(null, Amount(DynamicVars.Transfer()), TransferKind.Block, choiceContext, Owner, this, true);
    }
}
