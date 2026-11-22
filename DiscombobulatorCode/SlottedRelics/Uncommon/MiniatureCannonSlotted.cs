using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Uncommon;

public class MiniatureCannonSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 4,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MiniatureCannon>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MiniatureCannonPower>(3)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PowerCmd.Apply<MiniatureCannonPower>(
            choiceContext, 
            Owner.Creature, 
            Amount(DynamicVars["MiniatureCannonPower"]), 
            Owner.Creature, 
            null);
    }
}