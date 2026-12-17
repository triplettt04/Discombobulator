using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary>
/// Bone Tea and Ember Tea keep their combat count in a saved counter that overwrites the "Combats" var, so the upgrade
/// resets that counter once, when upgraded, instead of raising the var. A spent Tea comes back.
/// </summary>
internal static class TeaCounter
{
    public static void Reset(RelicModel relic, int combatsLeft, int fullCombats, Action<int> set)
    {
        if (combatsLeft >= fullCombats)
            return;
        set(fullCombats);
        if (relic.Status == RelicStatus.Disabled)
            relic.Status = RelicStatus.Normal;
    }

    /// <summary> Null when the counter is already full, since resetting it would do nothing. </summary>
    public static LocString? EffectText(LocString? text, int combatsLeft, int fullCombats)
    {
        if (combatsLeft >= fullCombats)
            return null;
        text?.Add("Combats", fullCombats);
        return text;
    }
}

/// <summary> Resets its combat counter. </summary>
public class BoneTeaUpgrade : CustomRelicUpgrade<BoneTea>
{
    private static int FullCombats => ModelDb.Relic<BoneTea>().CombatsLeft;

    protected override Task OnUpgraded(BoneTea relic, int newLevel)
    {
        TeaCounter.Reset(relic, relic.CombatsLeft, FullCombats, v => relic.CombatsLeft = v);
        return Task.CompletedTask;
    }

    protected override void ApplyEffectToPreview(BoneTea copy) =>
        TeaCounter.Reset(copy, copy.CombatsLeft, FullCombats, v => copy.CombatsLeft = v);

    protected override LocString? UpgradeEffectText(BoneTea relic) =>
        TeaCounter.EffectText(base.UpgradeEffectText(relic), relic.CombatsLeft, FullCombats);
}

/// <summary> +1 Strength, and resets its combat counter. </summary>
public class EmberTeaUpgrade : CustomRelicUpgrade<EmberTea>
{
    private static int FullCombats => ModelDb.Relic<EmberTea>().CombatsLeft;

    protected override void Apply(EmberTea relic, int newLevel) => relic.DynamicVars.Strength.UpgradeValueBy(1);

    protected override Task OnUpgraded(EmberTea relic, int newLevel)
    {
        TeaCounter.Reset(relic, relic.CombatsLeft, FullCombats, v => relic.CombatsLeft = v);
        return Task.CompletedTask;
    }

    protected override void ApplyEffectToPreview(EmberTea copy) =>
        TeaCounter.Reset(copy, copy.CombatsLeft, FullCombats, v => copy.CombatsLeft = v);

    protected override LocString? UpgradeEffectText(EmberTea relic) =>
        TeaCounter.EffectText(base.UpgradeEffectText(relic), relic.CombatsLeft, FullCombats);
}
