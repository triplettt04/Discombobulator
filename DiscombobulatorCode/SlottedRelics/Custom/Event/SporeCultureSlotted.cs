using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

public class SporeCultureSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SporeCulture>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new MushroomDebuffVar(relic => MushroomDebuffVar.Describe(relic, MushroomPool.Cultivated(relic.DescribedPlayer), amount: null))];

    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        var ids = MushroomPool.Cultivated(Owner).Select(p => MushroomPool.Model(p).Id).ToHashSet();
        var targets = CombatState.HittableEnemies
            .SelectMany(enemy => enemy.Powers.Where(p => ids.Contains(p.Id) && p.Amount != 0))
            .ToList();
        if (targets.Count == 0)
            return;

        var power = Owner.RunState.Rng.CombatTargets.NextItem(targets)!;
        await PowerCmd.ModifyAmount(choiceContext, power, power.Amount, Owner.Creature, null);
    }
}