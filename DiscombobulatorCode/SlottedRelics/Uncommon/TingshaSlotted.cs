using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Uncommon;

public class TingshaSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Tingsha>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Unpowered)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var numDiscards = DiscardCount(Owner);

        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        for (int i = 0; i < numDiscards; i++)
        {
            var randomTarget = Owner.RunState.Rng.CombatTargets.NextItem(combatState.HittableEnemies);
            if (randomTarget == null)
                return;
            VfxCmd.PlayOnCreatureCenter(randomTarget, "vfx/vfx_attack_blunt");
            await CreatureCmd.Damage(choiceContext, randomTarget, Amount(DynamicVars.Damage), ValueProp.Unpowered, Owner.Creature);
        }
    }
    
    private static int DiscardCount(Player player) => CombatManager.Instance.History.Entries
        .OfType<CardDiscardedEntry>()
        .Count(e => e.Actor == player.Creature);

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        preview.Add("Hits", DiscardCount(player));
        return true;
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}