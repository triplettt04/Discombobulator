using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Its copy of the first Exhausted Skill is Upgraded. </summary>
public class BurningSticksUpgrade : UpgradedCardUpgrade<BurningSticks>
{
    public override string HookName => nameof(BurningSticks.AfterCardExhausted);
}
