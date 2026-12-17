using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

public class ToxicBreathSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<ReinforcedBarrel>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<MushroomPower>(1),
        new PowerVar<PoisonPower>(12)
    ];
    
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PowerCmd.Apply<MushroomPower>(
            choiceContext, 
            Owner.Creature, 
            Amount(DynamicVars[MushroomPower.Name]), 
            Owner.Creature, 
            null);
        
        await PowerCmd.Apply<PoisonPower>(
            choiceContext, 
            CombatState.HittableEnemies,
            Amount(DynamicVars.Poison), 
            Owner.Creature, 
            null);
    }

    protected override void OnUpgrade() => DynamicVars.Poison.UpgradeValueBy(4);
}