using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class BigMushroomSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: int.MaxValue,
    currentCooldown: 0,
    relicId: ModelDb.GetId<BigMushroom>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new MaxHpVar(2),
        new PowerVar<MushroomPower>(1)
    ];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.GainMaxHp(Owner.Creature, Amount(DynamicVars.MaxHp));

        await PowerCmd.Apply<MushroomPower>(
            choiceContext,
            Owner.Creature,
            Amount(DynamicVars[MushroomPower.Name]),
            Owner.Creature,
            null);
    }

    protected override void OnUpgrade() => DynamicVars.MaxHp.UpgradeValueBy(1);
}
