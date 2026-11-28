using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Relics.Uncommon;

public class ExpansionModule() : DiscombobulatorRelic, IUpgradableRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Uncommon;
    
    public override bool HasUponPickupEffect => true;

    public const string SlotsKey = "Slots";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(SlotsKey, 2)];

    public override Task AfterObtained()
    {
        var currentSlots = SlottedRelicCatalog.SlotCount(Owner);
        if (currentSlots < SlottedRelicCatalog.MaxSlotCount)
        {
            var newSlots = Math.Clamp(DynamicVars[SlotsKey].IntValue, 0, SlottedRelicCatalog.MaxSlotCount - currentSlots);
            SlottedRelicsSpire.ExtraSlots[Owner] += newSlots;
        }
            
        return Task.CompletedTask;
    }

    public void OnUpgrade(int newLevel)
    {
        DynamicVars[SlotsKey].UpgradeValueBy(1);
    }
}