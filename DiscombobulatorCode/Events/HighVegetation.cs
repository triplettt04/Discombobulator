using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class HighVegetation() : DiscombobulatorEvent("luminous_choir")
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(8),
        new HealVar(15),
        new DynamicVar(FloatingSeeds.CombatsKey, FloatingSeeds.TotalCombats)
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, Harvest, Options + "HARVEST",
            HoverTipFactory.FromRelic<SporePouch>()).ThatDoesDamage(DynamicVars.HpLoss.BaseValue),
        new EventOption(this, Bite, Options + "BITE",
            HoverTipFactory.FromRelic<ToxicBreath>()),
        new EventOption(this, Cut, Options + "CUT",
            HoverTipFactory.FromRelic<FloatingSeeds>())
    ];

    private async Task Harvest()
    {
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Player.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        await RelicCmd.Obtain(ModelDb.Relic<SporePouch>().ToMutable(), Player);
        SetEventFinished(Page("HARVEST"));
    }

    private async Task Bite()
    {
        await CreatureCmd.Heal(Player.Creature, DynamicVars.Heal.BaseValue);
        await RelicCmd.Obtain(ModelDb.Relic<ToxicBreath>().ToMutable(), Player);
        SetEventFinished(Page("BITE"));
    }

    private async Task Cut()
    {
        await RelicCmd.Obtain(ModelDb.Relic<FloatingSeeds>().ToMutable(), Player);
        SetEventFinished(Page("CUT"));
    }
}
