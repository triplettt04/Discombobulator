using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

public class FairyHarvestSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FairyHarvest>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MushroomPower>(1)];

    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        await MushroomPower.GiveToAll(choiceContext, CombatState.HittableEnemies, Amount(DynamicVars[MushroomPower.Name]), Owner.Creature, null, this);
    }
}
