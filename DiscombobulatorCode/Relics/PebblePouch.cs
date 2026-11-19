using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics;

public class PebblePouch() : DiscombobulatorRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted)
    ];

    public override Task AfterObtained()
    {
        var pebbleId = ModelDb.GetId<RelicShapedPebble>();
        var slottedRelics = SlottedRelicCatalog.SlottedIds(Owner);
        if (!slottedRelics.Contains(pebbleId))
            slottedRelics.Add(pebbleId);
        return Task.CompletedTask;
    }
}