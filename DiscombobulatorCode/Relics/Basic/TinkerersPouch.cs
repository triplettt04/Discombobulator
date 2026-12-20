using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Relics.Basic;

public class TinkerersPouch() : DiscombobulatorRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Ancient;

    public override Task AfterCombatEnd(CombatRoom room)
    {
        //Get all relics and slotted relics available to upgrade
        var availableRelics = Owner.Relics.Where(RelicUpgrades.CanUpgrade).ToList();
        var availableSlottedRelics = SlottedRelicsSpire.SlottedRelics[Owner]?
            .Where(s => SlottedRelicUpgrades.CanUpgrade(Owner, s)).ToList() ?? [];
        
        int count = availableRelics.Count + availableSlottedRelics.Count;
        if (count == 0)
            return Task.CompletedTask;

        //Pick one at random using game RNG, and show it being upgraded
        var index = Owner.PlayerRng.NonCombatGeneration.NextInt(count);
        if (index < availableRelics.Count)
        {
            var relic = availableRelics[index];
            if (RelicUpgrades.Upgrade(relic, source: Id.Entry))
                RelicUpgradeVfx.PlayInventory(relic);
        }
        else
        {
            var relicId = availableSlottedRelics[index - availableRelics.Count];
            if (SlottedRelicUpgrades.Upgrade(Owner, relicId, Id.Entry))
                RelicUpgradeVfx.PlaySlotted(Owner, relicId);
        }

        Flash();
        return Task.CompletedTask;
    }
}