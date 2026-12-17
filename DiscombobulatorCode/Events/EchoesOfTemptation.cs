using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Events;

public class EchoesOfTemptation() : DiscombobulatorEvent("lost_wisp")
{
    public const int _baseGold = 50;
    public const int _goldVariance = 15;
    public const string _goldGain = "GoldGain";
    
    public override bool IsAllowed(IRunState runState) => runState.CurrentActIndex > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new GoldVar(_baseGold),
        new DynamicVar(_goldGain, _baseGold),
        new MaxHpVar(5)
    ];
    
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new (this, PickItUp, $"{Key}.pages.INITIAL.options.PICK_IT_UP",
            HoverTipFactory.FromRelic<TemptingMirage>()),
        new (this, ResistTheUrge, $"{Key}.pages.INITIAL.options.RESIST_THE_URGE")
    ];

    public override void CalculateVars()
    {
        var gold = DynamicVars.Gold;
        gold.BaseValue += Rng.NextInt(-_goldVariance, _goldVariance + 1);

        var goldGain = DynamicVars[_goldGain];
        goldGain.BaseValue += Rng.NextInt(-_goldVariance, _goldVariance + 1);
    }

    private async Task PickItUp()
    {
        if (Owner == null)
            return;

        await PlayerCmd.LoseGold(DynamicVars.Gold.BaseValue, Owner);
        await RelicCmd.Obtain(ModelDb.Relic<TemptingMirage>().ToMutable(), Owner);
        
        SetEventFinished(Page("PICK_IT_UP"));
    }

    private async Task ResistTheUrge()
    {
        if (Owner == null)
            return;
        
        await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
        await PlayerCmd.GainGold(DynamicVars[_goldGain].BaseValue, Owner);
        
        SetEventFinished(Page("RESIST_THE_URGE"));
    }
}