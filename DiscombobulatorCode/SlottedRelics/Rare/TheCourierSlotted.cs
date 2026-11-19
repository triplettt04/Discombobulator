using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class TheCourierSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 6,
    currentCooldown: 0,
    relicId: ModelDb.GetId<TheCourier>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = SlottedRelicMerchantSpire.PurchaseCount[Owner];
        if (count == 0)
            return;
        await PlayerCmd.GainGold(15 * count, Owner);
    }
}
