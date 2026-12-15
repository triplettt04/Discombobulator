using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics.Event;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

public class FairySporesUpgrade : CustomRelicUpgrade<FairySpores>
{
    protected override void Apply(FairySpores relic, int newLevel)
    {
        relic.DynamicVars[MushroomPower.Name].UpgradeValueBy(-1);
    }
}