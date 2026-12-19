using Discombobulator.DiscombobulatorCode.Powers.RollingEffects;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class HerbPower() : RollingEffectPower<HerbPower>
{
    public static string Name => "HerbPower";

    public override PowerType Type => PowerType.Buff;
    
    public static readonly IReadOnlyList<RollableEffect> SupportedPowers =
    [
        new(typeof(StrengthPower), 1, 1, false),
        new(typeof(DexterityPower), 1, 3, true),
        new(typeof(BlockNextTurnPower), 8, 15, true),
        new(typeof(BufferPower), 1, 1, true),
        new(typeof(ClarityPower), 3, null, false),
        new(typeof(DuplicationPower), 1, null, false),
        new(typeof(CoordinatePower), 3, 3, false),
        new(typeof(GigantificationPower), 1, null, false),
        new(typeof(IntangiblePower), 1, 1, false),
        new(typeof(PlatingPower), 4, 4, true),
        new(typeof(RadiancePower), 3, null, false),
        new(typeof(RegenPower), 4, 4, true),
        new(typeof(RetainHandPower), 1, null, false),
        new(typeof(RitualPower), 1, 1, false),
        new(typeof(AnticipatePower), 3, null, false),
        new(typeof(ThornsPower), 2, 1, false),
        new(typeof(EnergyNextTurnPower), 2, null, false),
        new(typeof(VigorPower), 8, 3, false),
        new(typeof(RagePower), 3, null, true),
        new(typeof(DoubleDamagePower), 1, null, false),
        new(typeof(DrawCardsNextTurnPower), 2, null, false),
        new(typeof(ReflectPower), 2, 1, false),
        new(typeof(FreePowerPower), 1, null, false),
        new(typeof(StretchPower), 7, null, false),
        new(typeof(PrepTimePower), 2, null, false),
        new(typeof(StrikeDummyPower), 2, null, false),
        new(typeof(PenNibPower), 1, null, false),
        new(typeof(MusicBoxPower), 1, null, false),
        new(typeof(MiniatureCannonPower), 2, null, false),
        new(typeof(VambracePower), 1, null, false),
        new(typeof(TungstenRodPower), 2, 3, false),
        new(typeof(VitruvianMinionPower), 1, null, false)
    ];

    public static readonly RollableEffectPool Pool = new("DISCOMBOBULATOR-HERB", SupportedPowers);

    protected override RollableEffectPool EffectPool => Pool;

    public override string AnalyticsKey => "herb";
}