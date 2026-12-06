using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class MrStrugglesSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MrStruggles>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(0, ValueProp.Unpowered)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
        if (turn <= 0)
            return;
        
        if (IsUpgraded)
            turn += Amount(DynamicVars.Damage);
        
        await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies, turn, ValueProp.Unpowered, Owner.Creature);
    }
}
