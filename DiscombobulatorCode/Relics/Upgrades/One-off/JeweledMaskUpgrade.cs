using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Upgrades the Power it puts into the Hand. </summary>
public class JeweledMaskUpgrade : UpgradedCardUpgrade<JeweledMask>
{
    public override string HookName => nameof(JeweledMask.BeforeHandDraw);
}
