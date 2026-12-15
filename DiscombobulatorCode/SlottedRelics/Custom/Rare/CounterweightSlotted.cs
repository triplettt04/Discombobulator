using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Rare;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Rare;

public class CounterweightSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 4,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Counterweight>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<OverchargePower>(2)];

    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        await PowerCmd.Apply<OverchargePower>(
            choiceContext,
            Owner.Creature,
            Amount(DynamicVars[OverchargePower.Name]),
            Owner.Creature,
            null);
    }
}