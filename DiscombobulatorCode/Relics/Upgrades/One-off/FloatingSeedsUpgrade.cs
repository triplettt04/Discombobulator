using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Localization;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Resets its combat counter. A spent Floating Seeds comes back. </summary>
public class FloatingSeedsUpgrade : CustomRelicUpgrade<FloatingSeeds>
{
    protected override Task OnUpgraded(FloatingSeeds relic, int newLevel)
    {
        relic.ResetCombats();
        return Task.CompletedTask;
    }

    protected override void ApplyEffectToPreview(FloatingSeeds copy) => copy.ResetCombats();

    /// <summary> Null when the counter is already full, since resetting it would do nothing. </summary>
    protected override LocString? UpgradeEffectText(FloatingSeeds relic)
    {
        if (relic.RemainingCombats >= FloatingSeeds.TotalCombats)
            return null;
        var text = base.UpgradeEffectText(relic);
        text?.Add(FloatingSeeds.CombatsKey, FloatingSeeds.TotalCombats);
        return text;
    }
}
