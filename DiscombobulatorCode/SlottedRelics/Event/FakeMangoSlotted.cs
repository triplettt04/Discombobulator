using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class FakeMangoSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: int.MaxValue,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FakeMango>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        if(Owner.RunState.Rng.CombatTargets.NextInt(2) == 0) //50% chance
            await CreatureCmd.GainMaxHp(Owner.Creature, Amount(DynamicVars.MaxHp));
    }
}
