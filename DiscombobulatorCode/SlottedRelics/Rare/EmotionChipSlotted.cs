using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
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
    private const string RandomDamage = "RandomDamage";
    private const string LowestDamage = "LowestDamage";
    private const string AllDamage = "AllDamage";
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(RandomDamage, 3, ValueProp.Unpowered),
        new BlockVar(2, ValueProp.Unpowered),
        new DamageVar(LowestDamage, 6, ValueProp.Unpowered),
        new EnergyVar(2),
        new DamageVar(AllDamage, 4, ValueProp.Unpowered)
    ];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var random = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
        if (random != null)
            await CreatureCmd.Damage(choiceContext, random, Amount(DynamicVars[RandomDamage]), ValueProp.Unpowered, Owner.Creature);
        await CreatureCmd.GainBlock(Owner.Creature, Amount(DynamicVars.Block), ValueProp.Unpowered, null);
        var lowest = CombatState.HittableEnemies.MinBy(e => e.CurrentHp);
        if (lowest != null)
            await CreatureCmd.Damage(choiceContext, lowest, Amount(DynamicVars[LowestDamage]), ValueProp.Unpowered, Owner.Creature);
        await PlayerCmd.GainEnergy(Amount(DynamicVars.Energy), Owner);
        await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies, Amount(DynamicVars[AllDamage]), ValueProp.Unpowered, Owner.Creature);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[RandomDamage].UpgradeValueBy(3);
        DynamicVars[LowestDamage].UpgradeValueBy(3);
        DynamicVars[AllDamage].UpgradeValueBy(2);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}
