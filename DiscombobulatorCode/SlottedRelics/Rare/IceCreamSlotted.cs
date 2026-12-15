using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class IceCreamSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<IceCream>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(0)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var energy = Owner.PlayerCombatState?.Energy ?? 0;
        
        if (energy <= 0)
            return;
        
        await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, Amount(DynamicVars.Energy) + energy, Owner.Creature, null);
    }
}
