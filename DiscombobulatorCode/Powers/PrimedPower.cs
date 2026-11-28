using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class PrimedPower() : DiscombobulatorPower, IModifySlottedRelicVar
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Name => "PrimedPower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon)];

    public decimal ModifySlottedRelicVar(DiscombobulatorSlottedRelic slottedRelic, DynamicVar dynamicVar, decimal amount)
    {
        return slottedRelic.Owner.Creature == Owner ? amount + Amount : amount;
    }
}