using Discombobulator.DiscombobulatorCode.Relics.Event;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Resets its combat counter. A spent Floating Seeds comes back. </summary>
public class FloatingSeedsUpgrade : CounterResetUpgrade<FloatingSeeds>
{
    protected override int CombatsLeft(FloatingSeeds relic) => relic.RemainingCombats;

    protected override int FullCombats(FloatingSeeds relic) => FloatingSeeds.TotalCombats;

    protected override void ResetCounter(FloatingSeeds relic) => relic.ResetCombats();
}
