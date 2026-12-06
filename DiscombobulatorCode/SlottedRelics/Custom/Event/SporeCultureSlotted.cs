using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using Discombobulator.DiscombobulatorCode.Vars;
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
        [new MushroomDebuffVar(relic => MushroomDebuffVar.Describe(relic, MushroomPower.Pool.BoostedEffects(relic.DescribedPlayer), amount: null)),
        new MultiplierVar(2)];

    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        var ids = MushroomPower.Pool.BoostedEffects(Owner).Select(p => p.Id).ToHashSet();
        var targets = CombatState.HittableEnemies
            .SelectMany(enemy => enemy.Powers.Where(p => ids.Contains(p.Id) && p.Amount != 0))
            .ToList();
        if (targets.Count == 0)
            return;

        var power = Owner.RunState.Rng.CombatTargets.NextItem(targets)!;
        await PowerCmd.ModifyAmount(choiceContext, power, power.Amount * (Amount(DynamicVars.Multiplier()) - 1), Owner.Creature, null);
    }
}