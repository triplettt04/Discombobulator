using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class SealOfGoldSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SealOfGold>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new GoldVar(1), new EnergyVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        if (Owner.Gold < Amount(DynamicVars.Gold))
            return;
        await PlayerCmd.LoseGold(Amount(DynamicVars.Gold), Owner, GoldLossType.Spent);
        await PlayerCmd.GainEnergy(Amount(DynamicVars.Energy), Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Energy.UpgradeValueBy(1);
    }
}
