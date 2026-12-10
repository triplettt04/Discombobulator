using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class TheCourierSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: int.MaxValue,
    currentCooldown: 0,
    relicId: ModelDb.GetId<TheCourier>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new GoldVar(15)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = SlottedRelicMerchantSpire.PurchaseCount[Owner];
        if (count == 0)
            return;
        await PlayerCmd.GainGold(Amount(DynamicVars.Gold) * count, Owner);
    }

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        preview.Add("Gold", Amount(DynamicVars.Gold) * SlottedRelicMerchantSpire.PurchaseCount[player]);
        return true;
    }
}
