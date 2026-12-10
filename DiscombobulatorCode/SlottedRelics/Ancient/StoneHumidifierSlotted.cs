using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class StoneHumidifierSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: int.MaxValue,
    currentCooldown: 0,
    relicId: ModelDb.GetId<StoneHumidifier>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = SlottedRelicRestSiteTally.Count(Owner, RelicId) / 2; //If put as DynamicVar, override OnUpgrade
        if (count == 0)
            return;
        await CreatureCmd.GainMaxHp(Owner.Creature, count * Amount(DynamicVars.MaxHp));
    }

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        preview.Add("MaxHp", SlottedRelicRestSiteTally.Count(player, RelicId) / 2 * Amount(DynamicVars.MaxHp));
        return true;
    }
}
