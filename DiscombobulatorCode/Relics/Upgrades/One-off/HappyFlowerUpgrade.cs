using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

public class HappyFlowerUpgrade : CustomRelicUpgrade<HappyFlower>
{
    private const string TurnsKey = "Turns";

    protected override void Apply(HappyFlower relic, int newLevel)
    {
        relic.DynamicVars[TurnsKey].UpgradeValueBy(-1);
        relic.TurnsSeen = Math.Min(relic.TurnsSeen, relic.DynamicVars[TurnsKey].IntValue - 1);
    }
}