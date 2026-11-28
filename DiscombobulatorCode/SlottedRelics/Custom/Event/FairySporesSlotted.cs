using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

public class FairySporesSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FairySpores>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MushroomPower>(1)];

    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        var enemy = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
        if (enemy != null)
            await PowerCmd.Apply<MushroomPower>(choiceContext, enemy, Amount(DynamicVars[MushroomPower.Name]), Owner.Creature, null);
    }
}
