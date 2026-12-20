using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// Relics that run out after some combats (Teas, Floating Seeds): the upgrade gives back all their combats once, when
/// upgraded, and a spent relic comes back. Its "upgradeEffect" text gets the full count as {Combats} and only shows
/// while the counter isn't already full.
/// </summary>
public abstract class CounterResetUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    protected abstract int CombatsLeft(TRelic relic);

    protected abstract int FullCombats(TRelic relic);

    /// <summary> Sets the relic's counter back to <see cref="FullCombats"/>. </summary>
    protected abstract void ResetCounter(TRelic relic);

    private void Reset(TRelic relic)
    {
        if (CombatsLeft(relic) >= FullCombats(relic))
            return;
        ResetCounter(relic);
        if (relic.Status == RelicStatus.Disabled)
            relic.Status = RelicStatus.Normal;
    }

    protected override Task OnUpgraded(TRelic relic, int newLevel)
    {
        Reset(relic);
        return Task.CompletedTask;
    }

    protected override void ApplyEffectToPreview(TRelic copy) => Reset(copy);

    protected override LocString? UpgradeEffectText(TRelic relic) =>
        CombatsLeft(relic) >= FullCombats(relic) ? null : EffectText(relic);

    protected override LocString? AppliedEffectText(TRelic relic) => EffectText(relic);

    private LocString? EffectText(TRelic relic)
    {
        var text = base.UpgradeEffectText(relic);
        text?.Add("Combats", FullCombats(relic));
        return text;
    }
}
