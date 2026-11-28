using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Rare;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Rare;

public class MyceliumNetworkSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MyceliumNetwork>()
)
{
    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        foreach (var enemy in CombatState.HittableEnemies.ToList())
        {
            if (enemy.GetPower<MushroomPower>() is { Amount: > 0 } mushrooms)
                await PowerCmd.ModifyAmount(choiceContext, mushrooms, mushrooms.Amount, Owner.Creature, null);
        }
    }
}