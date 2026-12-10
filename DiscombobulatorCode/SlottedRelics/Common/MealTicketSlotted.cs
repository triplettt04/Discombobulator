using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class MealTicketSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 8,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MealTicket>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(3)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = ShopCount(Owner);
        if (count == 0)
            return;
        await CreatureCmd.Heal(Owner.Creature, Amount(DynamicVars.Heal) * count, true);
    }

    private static int ShopCount(Player player) =>
        player.RunState.MapPointHistory.SelectMany(a => a).Count(e => e.MapPointType == MapPointType.Shop);

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        preview.Add("Heal", Amount(DynamicVars.Heal) * ShopCount(player));
        return true;
    }
}
