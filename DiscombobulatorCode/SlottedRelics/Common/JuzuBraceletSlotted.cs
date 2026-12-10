using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class JuzuBraceletSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<JuzuBracelet>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(1, ValueProp.Unpowered)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = UnknownRoomCount(Owner);
        for (int i = 0; i < count; i++)
        {
            var enemy = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
            if (enemy == null)
                return;
            await CreatureCmd.Damage(choiceContext, enemy, Amount(DynamicVars.Damage), ValueProp.Unpowered, Owner.Creature);
        }
    }
    
    private static int UnknownRoomCount(Player player) =>
        player.RunState.MapPointHistory.SelectMany(a => a).Count(e => e.MapPointType == MapPointType.Unknown);

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        preview.Add("Hits", UnknownRoomCount(player));
        return true;
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1);
    }
}
