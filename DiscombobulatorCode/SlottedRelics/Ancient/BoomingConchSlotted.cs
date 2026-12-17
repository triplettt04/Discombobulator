using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class BoomingConchSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<BoomingConch>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2), new EnergyVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CardPileCmd.Draw(choiceContext, Amount(DynamicVars.Cards), Owner);
        await PlayerCmd.GainEnergy(Amount(DynamicVars.Energy), Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1);
}
