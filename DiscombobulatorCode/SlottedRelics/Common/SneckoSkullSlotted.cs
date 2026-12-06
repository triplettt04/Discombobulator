using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class SneckoSkullSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SneckoSkull>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MultiplierVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var enemies = CombatState.HittableEnemies.Where(e => e.HasPower<PoisonPower>()).ToList();
        if (enemies.Count == 0)
            return;
        var enemy = Owner.RunState.Rng.CombatTargets.NextItem(enemies)!;
        await PowerCmd.Apply<PoisonPower>(choiceContext, enemy, enemy.GetPowerAmount<PoisonPower>() * (Amount(DynamicVars.Multiplier()) - 1), Owner.Creature, null);
    }
}
