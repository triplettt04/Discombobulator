using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Uncommon;

public class PlanisphereSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 5,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Planisphere>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = Owner.RunState.MapPointHistory.SelectMany(a => a).Count(e => e.MapPointType == MapPointType.Unknown);
        if (count == 0)
            return;
        await CreatureCmd.Heal(Owner.Creature, Amount(DynamicVars.Heal) * count, true);
    }
}
