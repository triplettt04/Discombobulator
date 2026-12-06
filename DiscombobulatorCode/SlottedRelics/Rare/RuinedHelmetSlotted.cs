using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class RuinedHelmetSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<RuinedHelmet>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MultiplierVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var strength = Owner.Creature.GetPower<StrengthPower>()?.Amount ?? 0;
        if (strength <= 0)
            return;
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, strength * (Amount(DynamicVars.Multiplier()) - 1), Owner.Creature, null);
    }
}
