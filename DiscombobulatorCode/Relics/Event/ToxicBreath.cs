using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Discombobulator.DiscombobulatorCode.Relics.Event;

public class ToxicBreath : DiscombobulatorRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Event;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<MushroomPower>(1),
        new PowerVar<PoisonPower>(4)
    ];

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (!participants.Contains(Owner.Creature))
            return;
        
        Flash();
        
        await PowerCmd.Apply<MushroomPower>(
            choiceContext, 
            Owner.Creature, 
            DynamicVars[MushroomPower.Name].BaseValue, 
            Owner.Creature, 
            null);
        
        await PowerCmd.Apply<PoisonPower>(
            choiceContext, 
            combatState.HittableEnemies, 
            DynamicVars.Poison.BaseValue, 
            Owner.Creature, 
            null);
    }
}