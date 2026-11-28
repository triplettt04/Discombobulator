using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class FestivePopperSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FestivePopper>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Unpowered)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        VfxCmd.PlayOnCreatureCenters(CombatState.HittableEnemies, "vfx/vfx_attack_slash");
        await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies, Amount(DynamicVars.Damage), ValueProp.Unpowered, Owner.Creature);
    }
}