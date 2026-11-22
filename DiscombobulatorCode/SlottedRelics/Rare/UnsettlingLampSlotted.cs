using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class UnsettlingLampSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 4,
    currentCooldown: 0,
    relicId: ModelDb.GetId<UnsettlingLamp>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var candidates = CombatState.HittableEnemies.Where(e => e.Powers.Any(SiphonCmd.IsCounterDebuff)).ToList();
        if (candidates.Count == 0)
            return;

        var enemy = Owner.RunState.Rng.CombatTargets.NextItem(candidates)!;
        foreach (var debuff in enemy.Powers.Where(SiphonCmd.IsCounterDebuff).ToList())
            await PowerCmd.ModifyAmount(choiceContext, debuff, debuff.Amount, Owner.Creature, null);
    }
}
