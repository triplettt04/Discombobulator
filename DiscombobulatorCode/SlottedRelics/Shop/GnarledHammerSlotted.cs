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

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class GnarledHammerSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<GnarledHammer>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Unpowered)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var attacks = AttackCount(Owner);

        for (int i = 0; i < attacks; i++)
        {
            var enemy = Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
            if (enemy == null)
                return;
            await CreatureCmd.Damage(choiceContext, enemy, Amount(DynamicVars.Damage), ValueProp.Unpowered,
                Owner.Creature);
        }
    }

    private static int AttackCount(Player player) =>
        PileType.Hand.GetPile(player).Cards.Count(c => c.Type is CardType.Attack);
    
    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        preview.Add("Hits", AttackCount(player));
        return true;
    }
}
