using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class FakeHappyFlowerSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FakeHappyFlower>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        if(Owner.RunState.Rng.CombatTargets.NextInt(2) == 0) //50% chance
            await PlayerCmd.GainEnergy(Amount(DynamicVars.Energy), Owner);
    }
    
    protected override void OnUpgrade() => DynamicVars[MaxCooldownKey].UpgradeValueBy(-1);
}
