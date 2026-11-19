using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class EmotionChipSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<EmotionChip>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var random = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
        if (random != null)
            await CreatureCmd.Damage(choiceContext, random, 3, ValueProp.Unpowered, Owner.Creature);
        await CreatureCmd.GainBlock(Owner.Creature, 2, ValueProp.Unpowered, null);
        var lowest = CombatState.HittableEnemies.MinBy(e => e.CurrentHp);
        if (lowest != null)
            await CreatureCmd.Damage(choiceContext, lowest, 6, ValueProp.Unpowered, Owner.Creature);
        await PlayerCmd.GainEnergy(2, Owner);
        await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies, 4, ValueProp.Unpowered, Owner.Creature);
    }
}
