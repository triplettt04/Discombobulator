using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class FragrantMushroomSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FragrantMushroom>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MushroomPower>(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var randomTarget = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);

        if (randomTarget == null)
            return;
        
        await PowerCmd.Apply<MushroomPower>(
            choiceContext,
            randomTarget,
            Amount(DynamicVars[MushroomPower.Name]),
            Owner.Creature,
            null);
    }
}
