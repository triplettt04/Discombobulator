using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Powers.RollingEffects;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

public class PruningShearsSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<PruningShears>()
)
{
    private const string BonusKey = "PruneBonus";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(BonusKey, 0),
        new MushroomDebuffVar(relic => MushroomDebuffVar.Describe(relic, MushroomPower.Pool.RemovedEffects(relic.DescribedPlayer),
            p => ((PruningShearsSlotted)relic).AmountFor(p, relic.DescribedPlayer?.RunState.Players.Count ?? 1)))
    ];

    protected override void OnUpgrade() => DynamicVars[BonusKey].UpgradeValueBy(1);

    protected override bool IsScaling(DynamicVar dynamicVar) => dynamicVar.Name != BonusKey && base.IsScaling(dynamicVar);

    private decimal AmountFor(RollableEffect power, int playerCount)
    {
        decimal amount = power.AmountFor(true, playerCount);
        return amount + Math.Sign(amount) * DynamicVars[BonusKey].BaseValue;
    }

    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        var pruned = MushroomPower.Pool.RemovedEffects(Owner);
        var enemy = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
        if (pruned.Count == 0 || enemy == null)
            return;

        var power = Owner.RunState.Rng.CombatTargets.NextItem(pruned);
        await PowerCmd.Apply(choiceContext, power.Model.ToMutable(), enemy,
            AmountFor(power, CombatState.Players.Count), Owner.Creature, null);
    }
}