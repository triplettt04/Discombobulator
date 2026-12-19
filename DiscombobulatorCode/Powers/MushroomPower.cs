using Discombobulator.DiscombobulatorCode.Powers.RollingEffects;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class MushroomPower() : RollingEffectPower<MushroomPower>
{
    public static string Name => "MushroomPower";

    public override PowerType Type => PowerType.Debuff;

    public static readonly IReadOnlyList<RollableEffect> SupportedPowers =
    [
        new(typeof(StrengthPower), -1, -1, false),
        new(typeof(DexterityPower), -1, null, false),
        new(typeof(DemisePower), 1, 2, true),
        new(typeof(DoomPower), 3, 10, true),
        new(typeof(PoisonPower), 2, 4, true),
        new(typeof(ShrinkPower), 1, 1, false),
        new(typeof(VulnerablePower), 1, 1, false),
        new(typeof(WeakPower), 1, 1, false),
        new(typeof(ManglePower), 2, 3, false),
        new(typeof(DebilitatePower), 1, 1, false),
        new(typeof(FrailPower), 1, null, false),
        new(typeof(TaintedPower), 2, 3, true),
        new(typeof(StranglePower), 1, 2, true),
    ];

    public static readonly RollableEffectPool Pool = new("DISCOMBOBULATOR-MUSHROOM", SupportedPowers);

    protected override RollableEffectPool EffectPool => Pool;

    public override string AnalyticsKey => "mushroom";
}
