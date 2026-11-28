using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Rare;

public class MyceliumNetwork() : DiscombobulatorRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<MushroomPower>()];

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature.Side == Owner.Creature.Side || creature.CombatState is not { } combatState ||
            creature.GetPower<MushroomPower>() is not { Amount: > 0 } mushrooms)
            return;

        var others = combatState.HittableEnemies.Where(e => e != creature && e.IsAlive).ToList();
        var target = Owner.RunState.Rng.CombatTargets.NextItem(others);
        if (target == null)
            return;

        Flash();
        await PowerCmd.Apply<MushroomPower>(choiceContext, target, mushrooms.Amount, Owner.Creature, null);
    }
}