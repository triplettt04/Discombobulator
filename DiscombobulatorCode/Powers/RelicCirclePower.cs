using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class RelicCirclePower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    public static string Name => "RelicCirclePower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon)];

    //TODO: Update after there are combat entries for siphon    
}