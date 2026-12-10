using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class GiryaSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 5,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Girya>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = SlottedRelicRestSiteTally.Count(Owner, RelicId);
        if (count == 0)
            return;
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, Amount(DynamicVars.Strength) * count, Owner.Creature, null);
    }

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        preview.Add("Strength", Amount(DynamicVars.Strength) * SlottedRelicRestSiteTally.Count(player, RelicId));
        return true;
    }

    protected override void OnUpgrade()
    {
        DynamicVars[MaxCooldownKey].UpgradeValueBy(-1);
    }
}
