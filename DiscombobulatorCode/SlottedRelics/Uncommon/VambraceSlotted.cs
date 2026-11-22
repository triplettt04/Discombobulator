using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Uncommon;

public class VambraceSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Vambrace>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PowerCmd.Apply<VambracePower>(choiceContext, Owner.Creature, Amount(DynamicVars.Cards), Owner.Creature, null);
    }
}
