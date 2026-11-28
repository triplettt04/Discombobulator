using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Relics.Rare;

public class FluctuatingModule() : DiscombobulatorRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)];
    
    //Logic is in RerollCmd.GetRerollCards
}