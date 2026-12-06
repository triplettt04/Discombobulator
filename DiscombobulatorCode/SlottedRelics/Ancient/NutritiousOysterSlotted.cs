using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class NutritiousOysterSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: int.MaxValue,
    currentCooldown: 0,
    relicId: ModelDb.GetId<NutritiousOyster>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.GainMaxHp(Owner.Creature, Amount(DynamicVars.MaxHp));
    }
}
