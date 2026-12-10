using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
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
        var damage = DamageFor(Owner);
        if (damage <= 0)
            return;

        await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies, damage, ValueProp.Unpowered, Owner.Creature);
    }

    /// <summary> The turn number, plus the upgrade's bonus damage. 0 before the first turn. </summary>
    private int DamageFor(Player player)
    {
        var turn = player.PlayerCombatState?.TurnNumber ?? 0;
        if (turn <= 0)
            return 0;
        return IsUpgraded ? turn + Amount(DynamicVars.Damage) : turn;
    }

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        preview.Add("Damage", DamageFor(player));
        return true;
    }
}
