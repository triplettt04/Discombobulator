using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Potions;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Basic;

public class SidePouch() : DiscombobulatorRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Starter;
    
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<TinkerersPouch>();

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted)
    ];

    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        var pebbleId = ModelDb.GetId<RelicShapedPebble>();
        var barkId = ModelDb.GetId<RelicShapedBark>();
        var slottedRelics = SlottedRelicCatalog.SlottedIds(Owner);
        
        if (!slottedRelics.Contains(pebbleId))
            slottedRelics.Add(pebbleId);
        
        if (!slottedRelics.Contains(barkId))
            slottedRelics.Add(barkId);

        await PotionCmd.TryToProcure<LubricantPotion>(Owner);
    }
}