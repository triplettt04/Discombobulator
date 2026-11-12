using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class FluctuatingPower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Single;

    public static string Name => "FluctuatingPower";
}