using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class DiamondDiademSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<DiamondDiadem>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(20, ValueProp.Unpowered), new PowerVar<BlurPower>(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Amount(DynamicVars.Block), ValueProp.Unpowered, null);
        await PowerCmd.Apply<BlurPower>(choiceContext, Owner.Creature, Amount(DynamicVars["BlurPower"]), Owner.Creature, null);
    }

    protected override void OnUpgrade() => DynamicVars["BlurPower"].UpgradeValueBy(1);
}
