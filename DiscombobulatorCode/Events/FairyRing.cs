using Discombobulator.DiscombobulatorCode.Cards.Common;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class FairyRing() : DiscombobulatorEvent("morphic_grove")
{
    private const string CombatsKey = "Combats";
    private const string SporesKey = "SporesMushrooms";
    private const string HarvestKey = "HarvestMushrooms";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new MaxHpVar(5),
        new DynamicVar(CombatsKey, FairyRingRelic.TotalCombats),
        new DynamicVar(SporesKey, ModelDb.Relic<FairySpores>().MushroomAmount),
        new DynamicVar(HarvestKey, ModelDb.Relic<FairyHarvest>().MushroomAmount)
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, StepInside, $"{Key}.pages.INITIAL.options.STEP_INSIDE",
            HoverTipFactory.FromRelic<FairySpores>()),
        new EventOption(this, Harvest, $"{Key}.pages.INITIAL.options.HARVEST",
            HoverTipFactory.FromRelic<FairyHarvest>()),
        new EventOption(this, PickOne, $"{Key}.pages.INITIAL.options.PICK_ONE",
            HoverTipFactory.FromCardWithCardHoverTips<FungiSoup>())
    ];

    private async Task StepInside()
    {
        if (Owner == null)
            return;

        await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
        await RelicCmd.Obtain(ModelDb.Relic<FairySpores>().ToMutable(), Owner);
        SetEventFinished(Page("STEP_INSIDE"));
    }

    private async Task Harvest()
    {
        if (Owner == null)
            return;
        await RelicCmd.Obtain(ModelDb.Relic<FairyHarvest>().ToMutable(), Owner);
        SetEventFinished(Page("HARVEST"));
    }

    private async Task PickOne()
    {
        if (Owner == null)
            return;
        var card = Owner.RunState.CreateCard<FungiSoup>(Owner);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 2f);
        SetEventFinished(Page("PICK_ONE"));
    }
}
