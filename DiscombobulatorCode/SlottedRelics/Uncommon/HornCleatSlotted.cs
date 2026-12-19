using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Uncommon;

public class HornCleatSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<HornCleat>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(14, ValueProp.Unpowered)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Amount(DynamicVars.Block), ValueProp.Unpowered, null);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(6);
}
