using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Adds an Upgraded random Wah, Cho or Ki card at the start of combat. </summary>
public class OcarinaUpgrade : UpgradedCardUpgrade<Ocarina>
{
    public override string HookName => nameof(Ocarina.BeforeHandDraw);
}
