using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class MysticLighterSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MysticLighter>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MysticLighterPower>(9)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PowerCmd.Apply<MysticLighterPower>(
            choiceContext, 
            Owner.Creature, 
            Amount(DynamicVars[MysticLighterPower.Name]), 
            Owner.Creature, 
            null);
    }
}