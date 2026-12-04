using BaseLib.Abstracts;
using Discombobulator.DiscombobulatorCode.Cards.Common;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class MulchPower : CustomTemporaryPowerModelWrapper<Mulch, DexterityPower>
{
    public static string Name => "MulchPower";
    public override string CustomPackedIconPath => "mulch_power.png".PowerImagePath();
    public override string CustomBigIconPath => "mulch_power.png".BigPowerImagePath();
    public override string CustomBigBetaIconPath => "mulch_power.png".BigPowerImagePath();
}
