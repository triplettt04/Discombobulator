using Discombobulator.DiscombobulatorCode.Patches;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class RelicFence() : DiscombobulatorEvent("relic_trader")
{
    private const int MaxTrades = 3;
    private const string CurseKey = "Curse";
    private const string CooldownKey = "CooldownIncrease";

    private static string OwnedKey(int i) => $"Owned{i}";
    private static string NewKey(int i) => $"New{i}";

    private List<ModelId>? _owned;
    private List<RelicModel>? _new;
    private CardModel? _curse;
    
    public override bool IsAllowed(IRunState runState)
    {
        return base.IsAllowed(runState) && 
               runState.CurrentActIndex != 0 && 
               runState.Players.All(p => SlottedRelicCatalog.SlottedIds(p)
                   .Count(id => NextRarity(Rarity(id)) != null) >= MaxTrades);
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(OwnedKey(0)), new StringVar(NewKey(0)),
        new StringVar(OwnedKey(1)), new StringVar(NewKey(1)),
        new StringVar(OwnedKey(2)), new StringVar(NewKey(2)),
        new StringVar(CurseKey),
        new DynamicVar(CooldownKey, 1)
    ];

    private static RelicRarity? NextRarity(RelicRarity rarity) => rarity switch
    {
        RelicRarity.Starter => RelicRarity.Common,
        RelicRarity.Common => RelicRarity.Uncommon,
        RelicRarity.Uncommon => RelicRarity.Rare,
        _ => null
    };

    private static RelicRarity Rarity(ModelId relicId) => ModelDb.GetById<RelicModel>(relicId).Rarity;

    private List<ModelId> OwnedSlottedRelics => _owned ??=
        SlottedRelicCatalog.SlottedIds(Player)
            .Where(id => NextRarity(Rarity(id)) != null)
            .ToList()
            .StableShuffle(Rng)
            .Take(Math.Min(MaxTrades, SlottedRelicCatalog.SlotCount(Player)))
            .ToList();

    private List<RelicModel> NewRelics => _new ??=
        OwnedSlottedRelics
            .Select(id => RelicFactory.PullNextRelicFromFront(Player, NextRarity(Rarity(id))!.Value,
                SlottedRelicCatalog.IsSlottable))
            .ToList();

    private int NewLevel(int index) => Math.Min(
        SlottedRelicUpgrades.Level(Player, OwnedSlottedRelics[index]),
        SlottedRelicCatalog.ForRelic(NewRelics[index].Id).MaxUpgradeLevel);

    private static string SlottedTitle(ModelId relicId, int level)
    {
        var title = ModelDb.GetById<RelicModel>(relicId).Title;
        return (level > 0 ? RelicUpgradeTitlePatch.Upgraded(title) : title).GetFormattedText();
    }

    private string OwnedTitle(int index) =>
        SlottedTitle(OwnedSlottedRelics[index], SlottedRelicUpgrades.Level(Player, OwnedSlottedRelics[index]));

    private string NewTitle(int index) => SlottedTitle(NewRelics[index].Id, NewLevel(index));

    private CardModel Curse => _curse ??=
        Rng.NextItem(ModelDb.CardPool<CurseCardPool>()
            .GetUnlockedCards(Player.UnlockState, Player.RunState.CardMultiplayerConstraint)
            .Where(c => c.CanBeGeneratedByModifiers)
            .OrderBy(c => c.Id)
            .ToList())!;

    private bool CanPryOpen =>
        SlottedRelicCatalog.CanSlot(Player) && SlottedRelicCatalog.SlotCount(Player) < SlottedRelicCatalog.MaxSlotCount;

    public override void CalculateVars()
    {
        for (int i = 0; i < OwnedSlottedRelics.Count && i < NewRelics.Count; i++)
        {
            ((StringVar)DynamicVars[OwnedKey(i)]).StringValue = OwnedTitle(i);
            ((StringVar)DynamicVars[NewKey(i)]).StringValue = NewTitle(i);
        }
        ((StringVar)DynamicVars[CurseKey]).StringValue = Curse.Title;
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();
        for (int i = 0; i < OwnedSlottedRelics.Count && i < NewRelics.Count; i++)
        {
            int index = i;
            var title = GetOptionTitle(Options + "TRADE");
            var description = GetOptionDescription(Options + "TRADE");
            if (title == null || description == null)
                continue;
            
            description.Add("Owned", OwnedTitle(i));
            description.Add("New", NewTitle(i));
            
            options.Add(new EventOption(
                this, 
                () => Trade(index),
                title, 
                description, 
                Options + "TRADE", 
                TradeHoverTips(i)));
        }

        options.Add(CanPryOpen
            ? new EventOption(this, PryOpen, Options + "PRY_OPEN", HoverTipFactory.FromCard(Curse))
            : new EventOption(this, null, Options + "PRY_OPEN_LOCKED"));

        // Nothing to trade and no slot to pry open: just leave.
        if (options.All(o => o.IsLocked))
            options.Add(new EventOption(this, Leave, Options + "LEAVE"));

        return options;
    }

    private async Task Trade(int index)
    {
        var oldId = OwnedSlottedRelics[index];
        // Read these before the old relic's level is cleared.
        int newLevel = NewLevel(index);
        string oldTitle = OwnedTitle(index);
        string newTitle = NewTitle(index);

        var newRelic = await RelicCmd.Obtain(NewRelics[index].ToMutable(), Player);
        
        var ids = SlottedRelicCatalog.SlottedIds(Player);
        int slot = ids.IndexOf(oldId);
        SlottedRelicUpgrades.SetLevel(Player, oldId, 0);
        Relics.RelicUpgrades.ClearSlottedEffects(Player, oldId);
        SlottedRelicCatalog.TakeFromRelics(Player, newRelic);
        if (slot >= 0)
            ids[slot] = newRelic.Id;
        else
            ids.Add(newRelic.Id);
        SlottedRelicsSpire.SlottedRelics[Player] = ids;

        while (SlottedRelicUpgrades.Level(Player, newRelic.Id) < newLevel &&
               SlottedRelicUpgrades.Upgrade(Player, newRelic.Id, Id.Entry)) { }

        SlottedRelicModifications.IncreaseCooldown(Player, newRelic.Id, DynamicVars[CooldownKey].IntValue);
        TallyPick("trade_out", oldId);
        TallyPick("trade_in", newRelic.Id);

        var description = Page("TRADE");
        description.Add("Owned", oldTitle);
        description.Add("New", newTitle);
        SetEventFinished(description);
    }

    private async Task PryOpen()
    {
        SlottedRelicsSpire.GainedSlots[Player]++;
        await CardPileCmd.AddCursesToDeck([Curse], Player);

        var description = Page("PRY_OPEN");
        description.Add(CurseKey, Curse.Title);
        SetEventFinished(description);
    }

    private IEnumerable<IHoverTip> TradeHoverTips(int index)
    {
        var newRelic = SlottedRelicCatalog.RelicForDisplay(Player, NewRelics[index].Id);
        Relics.RelicUpgrades.SetLevel(newRelic, NewLevel(index));
        return
        [
            SlottedRelicTips.Merged(SlottedRelicCatalog.RelicFormForDisplay(Player, OwnedSlottedRelics[index])),
            SlottedRelicTips.Merged(newRelic)
        ];
    }
}
