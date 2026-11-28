using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Event;

public class SporePouch() : DiscombobulatorRelic
{
    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MushroomPower>(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<MushroomPower>()];

    private bool _usedThisCombat;
    private int? _usedInBatch;

    private bool CanBoost => !_usedThisCombat || (_usedInBatch != null && _usedInBatch == MushroomPower.GiveBatch.Current);

    public override Task BeforeCombatStart()
    {
        _usedThisCombat = false;
        _usedInBatch = null;
        return Task.CompletedTask;
    }

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource)
    {
        if (!CanBoost || power is not MushroomPower || giver != Owner.Creature ||
            target == null || target.Side == giver.Side)
            return 0;

        return DynamicVars[MushroomPower.Name].BaseValue;
    }

    // Only called for an actual application (not previews), so this is where the bonus is used up.
    public override Task AfterModifyingPowerAmountGiven(PowerModel power)
    {
        if (_usedThisCombat)
            return Task.CompletedTask;

        _usedThisCombat = true;
        _usedInBatch = MushroomPower.GiveBatch.Current;
        Flash();
        return Task.CompletedTask;
    }
}