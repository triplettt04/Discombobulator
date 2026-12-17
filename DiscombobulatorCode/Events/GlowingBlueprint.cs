using Discombobulator.DiscombobulatorCode.Potions;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Events;

public class GlowingBlueprint() : DiscombobulatorEvent("tablet_of_truth")
{
    private const int HpLossBase = 7;
    private const int HpLossVariance = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(HpLossBase)];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, TakeIt, $"{Key}.pages.INITIAL.options.TAKE_IT",
            HoverTipFactory.FromRelic<GreaseCan>()).ThatDoesDamage(DynamicVars.HpLoss.BaseValue),
        new (this, LookPastIt, $"{Key}.pages.INITIAL.options.LOOK_PAST_IT",
            HoverTipFactory.FromPotion<LubricantPotion>())
    ];

    public override void CalculateVars()
    {
        var hpLoss = DynamicVars.HpLoss;
        hpLoss.BaseValue += Rng.NextInt(-HpLossVariance, HpLossVariance + 1);
    }

    private async Task TakeIt()
    {
        if (Owner == null)
            return;

        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        await RelicCmd.Obtain(ModelDb.Relic<GreaseCan>().ToMutable(), Owner);
        
        SetEventFinished(Page("TAKE_IT"));
    }

    private async Task LookPastIt()
    {
        if (Owner == null)
            return;
        
        await RewardsCmd.OfferCustom(Owner, [
            new PotionReward(ModelDb.Potion<LubricantPotion>().ToMutable(), Owner)
        ]);
        
        SetEventFinished(Page("LOOK_PAST_IT"));
    }
}