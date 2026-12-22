using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class PreciseScissorsSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<PreciseScissors>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(1, ValueProp.Unpowered)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var attacks = DamageFor(Owner);
        for (int i = 0; i < attacks; i++)
        {
            var enemy = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
            if (enemy == null)
                return;
            await CreatureCmd.Damage(choiceContext, enemy, Amount(DynamicVars.Damage), ValueProp.Unpowered,
                Owner.Creature);
        }
    }

    private static int DamageFor(Player player) => PileType.Draw.GetPile(player).Cards.Count;

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        preview.Add("Hits", DamageFor(player));
        return true;
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}
