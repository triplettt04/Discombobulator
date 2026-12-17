using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Adds an Upgraded random Attack each turn. </summary>
public class CrossbowUpgrade : UpgradedCardUpgrade<Crossbow>
{
    public override string HookName => nameof(Crossbow.AfterSideTurnStart);
}
