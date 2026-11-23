using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class GardeningGlovesPower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Single;

    public static string Name => "GardeningGlovesPower";

    public const int Options = 3;

    public const string OptionsVar = "Options";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(OptionsVar, Options)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)
    ];
}