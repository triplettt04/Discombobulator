using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// Bone Tea and Ember Tea keep their combat count in a saved counter that overwrites the "Combats" var, so the upgrade
/// adds a combat to that counter once, when upgraded, instead of raising the var. A spent Tea comes back for it.
/// </summary>
internal static class TeaCombats
{
    public static void AddCombat(RelicModel relic, Func<int> get, Action<int> set)
    {
        set(Math.Max(get(), 0) + 1);
        if (relic.Status == RelicStatus.Disabled)
            relic.Status = RelicStatus.Normal;
    }
}

/// <summary> Upgrades your starting hand in 1 more combat. </summary>
public class BoneTeaUpgrade : CustomRelicUpgrade<BoneTea>
{
    protected override Task OnUpgraded(BoneTea relic, int newLevel)
    {
        TeaCombats.AddCombat(relic, () => relic.CombatsLeft, v => relic.CombatsLeft = v);
        return Task.CompletedTask;
    }
}

/// <summary> +1 Strength, and 1 more combat. </summary>
public class EmberTeaUpgrade : CustomRelicUpgrade<EmberTea>
{
    protected override void Apply(EmberTea relic, int newLevel) => relic.DynamicVars.Strength.UpgradeValueBy(1);

    protected override Task OnUpgraded(EmberTea relic, int newLevel)
    {
        TeaCombats.AddCombat(relic, () => relic.CombatsLeft, v => relic.CombatsLeft = v);
        return Task.CompletedTask;
    }
}
