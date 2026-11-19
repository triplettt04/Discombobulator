using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class UndyingSigilSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<UndyingSigil>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var doomed = DoomPower.GetDoomedCreatures(CombatState.HittableEnemies);
        if (doomed.Count == 0)
            return;
        await DoomPower.DoomKill([Owner.RunState.Rng.CombatTargets.NextItem(doomed)!]);
    }
}
