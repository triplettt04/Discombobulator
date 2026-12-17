using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Its copy of the last Attack is Upgraded. </summary>
public class HistoryCourseUpgrade : UpgradedCardUpgrade<HistoryCourse>
{
    public override string HookName => nameof(HistoryCourse.AfterAutoPrePlayPhaseEntered);
}
