using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Powers.RollingEffects;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class TheMycologist() : DiscombobulatorEvent("hungry_for_mushrooms")
{
    private static readonly bool[] IsPrune = [true, true, false, false];

    private List<RollableEffect>? _offered;

    public override bool IsAllowed(IRunState runState)
    {
        return base.IsAllowed(runState) && runState.Players.Any(
            p => p.Deck.Cards.Any(
                c => c.DynamicVars.ContainsKey(MushroomPower.Name) || 
                     c.DynamicVars.ContainsKey(OvergrowthPower.Name)));
    }

    private List<RollableEffect> Offered
    {
        get
        {
            if (_offered != null)
                return _offered;

            var available = MushroomPower.Pool.Available(Player)
                .OrderBy(p => p.PowerType.FullName, StringComparer.Ordinal)
                .ToList();
            
            _offered = Enumerable.Range(0, available.Count).ToList()
                .StableShuffle(Rng)
                .Take(IsPrune.Length)
                .Select(i => available[i])
                .ToList();
            return _offered;
        }
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();
        bool canPrune = MushroomPower.Pool.Available(Player).Count > 1;
        
        for (int i = 0; i < Offered.Count; i++)
        {
            int index = i;
            bool prune = IsPrune[i];
            if (prune && !canPrune)
                continue;

            List<IHoverTip> tips =
            [
                HoverTipFactory.FromPower(Offered[i].Model),
                .. prune ? HoverTipFactory.FromRelic<PruningShears>() : HoverTipFactory.FromRelic<SporeCulture>()
            ];
            var option = new EventOption(this, () => Choose(index), Options + (prune ? "PRUNE" : "CULTIVATE"), tips);
            option.Description.Add("Debuff", Offered[i].Title);
            options.Add(option);
        }

        if (options.Count == 0)
            options.Add(new EventOption(this, Leave, Options + "LEAVE"));
        return options;
    }

    private async Task Choose(int index)
    {
        var power = Offered[index];
        bool prune = IsPrune[index];
        // Every option shown, as GenerateInitialOptions showed them (the pool hasn't changed yet), so picks can be read against offers
        bool canPrune = MushroomPower.Pool.Available(Player).Count > 1;
        for (int i = 0; i < Offered.Count; i++)
            if (!IsPrune[i] || canPrune)
                Analytics.ModAnalytics.MycologistOffered(Owner, IsPrune[i], Offered[i].Id);
        TallyPick(prune ? "prune" : "cultivate", power.Id);
        if (prune)
            MushroomPower.Pool.Remove(Player, power);
        else
            MushroomPower.Pool.Boost(Player, power);

        RelicModel relic = prune ? ModelDb.Relic<PruningShears>() : ModelDb.Relic<SporeCulture>();
        if (Player.Relics.All(r => r.Id != relic.Id))
            await RelicCmd.Obtain(relic.ToMutable(), Player);

        var description = Page(prune ? "PRUNE" : "CULTIVATE");
        description.Add("Debuff", power.Title);
        SetEventFinished(description);
    }
}