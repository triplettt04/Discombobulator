using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Uncommon;

public class SelfFormingClaySlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SelfFormingClay>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Unpowered)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = HpLossCount(Owner);
        if (count == 0)
            return;
        await CreatureCmd.GainBlock(Owner.Creature, Amount(DynamicVars.Block) * count, ValueProp.Unpowered, null);
    }

    private static int HpLossCount(Player player) => CombatManager.Instance.History.Entries
        .OfType<DamageReceivedEntry>()
        .Count(e => e.Receiver == player.Creature && e.Result.UnblockedDamage > 0);

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        preview.Add("Block", Amount(DynamicVars.Block) * HpLossCount(player));
        return true;
    }
}
