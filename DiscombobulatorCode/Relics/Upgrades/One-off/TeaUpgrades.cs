using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

// Bone Tea and Ember Tea keep their combat count in a saved counter that overwrites the "Combats" var, so the upgrade
// resets that counter instead of raising the var.

/// <summary> Resets its combat counter. </summary>
public class BoneTeaUpgrade : CounterResetUpgrade<BoneTea>
{
    protected override int CombatsLeft(BoneTea relic) => relic.CombatsLeft;

    protected override int FullCombats(BoneTea relic) => ModelDb.Relic<BoneTea>().CombatsLeft;

    protected override void ResetCounter(BoneTea relic) => relic.CombatsLeft = FullCombats(relic);
}

/// <summary> +1 Strength, and resets its combat counter. </summary>
public class EmberTeaUpgrade : CounterResetUpgrade<EmberTea>
{
    protected override void Apply(EmberTea relic, int newLevel) => relic.DynamicVars.Strength.UpgradeValueBy(1);

    protected override int CombatsLeft(EmberTea relic) => relic.CombatsLeft;

    protected override int FullCombats(EmberTea relic) => ModelDb.Relic<EmberTea>().CombatsLeft;

    protected override void ResetCounter(EmberTea relic) => relic.CombatsLeft = FullCombats(relic);
}
