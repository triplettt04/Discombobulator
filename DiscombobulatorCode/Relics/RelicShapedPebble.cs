using Discombobulator.DiscombobulatorCode.Cards.Token;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics;

public class RelicShapedPebble() : DiscombobulatorRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon),
        HoverTipFactory.FromCard<Pebble>()
    ];

    public override Task AfterObtained()
    {
        var slottedRelics = SlottedRelicsSpire.SlottedRelics[Owner];
        if (slottedRelics == null)
            return Task.CompletedTask;
        slottedRelics.Add(ModelDb.GetId<RelicShapedPebbleSlotted>());
        SlottedRelicsSpire.SlottedRelics[Owner] = slottedRelics; // Might not be needed
        return Task.CompletedTask;
    }
}