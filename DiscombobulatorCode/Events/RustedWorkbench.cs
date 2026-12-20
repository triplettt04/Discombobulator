using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class RustedWorkbench() : DiscombobulatorEvent("tinker_time")
{
    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) && runState.CurrentActIndex >= 1;

    private const string TuneUpHpKey = "TuneUpMaxHpLoss";
    private const string OverhaulHpKey = "OverhaulMaxHpLoss";
    private const string SlotsLostKey = "SlotsLost";
    private const string CooldownKey = "CooldownReduction";
    private const int SlotsLost = 2;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(TuneUpHpKey, 3),
        new DynamicVar(OverhaulHpKey, 8),
        new DynamicVar(SlotsLostKey, SlotsLost),
        new DynamicVar(CooldownKey, 1)
    ];

    private decimal TuneUpHp => DynamicVars[TuneUpHpKey].BaseValue;
    private decimal OverhaulHp => DynamicVars[OverhaulHpKey].BaseValue;

    private List<ModelId> TuneUpCandidates() =>
        SlottedRelicCatalog.SlottedIds(Player)
            .Where(id => SlottedRelicCatalog.Create(id, Player).MaxCooldown > 0)
            .ToList();

    private List<ModelId> OverhaulCandidates() =>
        SlottedRelicCatalog.SlottedIds(Player)
            .Where(id => SlottedRelicUpgrades.CanUpgrade(Player, id))
            .ToList();

    private List<ModelId> OverclockCandidates() =>
        SlottedRelicCatalog.SlotCount(Player) - SlotsLost < SlottedRelicCatalog.MinSlotCount
            ? []
            : SlottedRelicCatalog.SlottedIds(Player)
                .Where(id => !SlottedRelicModifications.IsDoubled(Player, id))
                .ToList();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>
        {
            TuneUpCandidates().Count > 0
                ? new EventOption(this, TuneUp, Options + "TUNE_UP")
                    .ThatDecreasesMaxHp(TuneUpHp)
                    .ThatWillKillPlayerIf(p => p.Creature.MaxHp <= TuneUpHp)
                : new EventOption(this, null, Options + "TUNE_UP_LOCKED"),

            OverhaulCandidates().Count > 0
                ? new EventOption(this, Overhaul, Options + "OVERHAUL")
                    .ThatDecreasesMaxHp(OverhaulHp)
                    .ThatWillKillPlayerIf(p => p.Creature.MaxHp <= OverhaulHp)
                : new EventOption(this, null, Options + "OVERHAUL_LOCKED"),

            OverclockCandidates().Count > 0
                ? new EventOption(this, Overclock, Options + "OVERCLOCK")
                : new EventOption(this, null, Options + "OVERCLOCK_LOCKED"),
            new EventOption(this, Leave, Options + "LEAVE")
        };

        return options;
    }

    private async Task TuneUp()
    {
        var candidates = TuneUpCandidates();
        await LoseMaxHp(TuneUpHp);

        var relicId = Rng.NextItem(candidates)!;
        SlottedRelicModifications.ReduceCooldown(Player, relicId, DynamicVars[CooldownKey].IntValue);
        TallyPick("tune_up", relicId);

        var description = Page("TUNE_UP");
        description.Add("Relic", RelicTitle(relicId));
        SetEventFinished(description);
    }

    private async Task Overhaul()
    {
        var candidates = OverhaulCandidates();
        await LoseMaxHp(OverhaulHp);

        foreach (var relicId in candidates)
            SlottedRelicUpgrades.Upgrade(Player, relicId, Id.Entry);

        SetEventFinished(Page("OVERHAUL"));
    }

    private async Task Overclock()
    {
        var candidates = OverclockCandidates();
        int? index = await ChooseIndex(Player, () => RelicPickScreen.Show(
            candidates.Select(PickOption).ToList(),
            new LocString("events", $"{Key}.overclockPrompt")));

        if (index is not { } i || i < 0 || i >= candidates.Count)
        {
            SetEventState(InitialDescription, GenerateInitialOptions());
            return;
        }

        var chosen = candidates[i];
        SlottedRelicModifications.SetDoubled(Player, chosen);
        TallyPick("overclock", chosen);
        SlottedRelicsSpire.LostSlots[Player] += SlotsLost;
        UnslotOverflow(Player, keep: chosen);
        await RelicUpgrades.RunUpgradeEffects(Player);

        var description = Page("OVERCLOCK");
        description.Add("Relic", RelicTitle(chosen));
        SetEventFinished(description);
    }

    private static void UnslotOverflow(Player player, ModelId keep)
    {
        var ids = SlottedRelicCatalog.SlottedIds(player);
        int slots = SlottedRelicCatalog.SlotCount(player);
        while (ids.Count > slots)
        {
            int last = ids.FindLastIndex(id => id != keep);
            if (last < 0)
                break;

            var relicId = ids[last];
            ids.RemoveAt(last);
            SlottedRelicCatalog.ReturnToRelics(player, relicId);
        }
        SlottedRelicsSpire.SlottedRelics[player] = ids;
    }

    private async Task LoseMaxHp(decimal amount)
    {
        var creature = Player.Creature;
        if (amount >= creature.MaxHp)
        {
            await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), creature, creature.MaxHp - 1, null);
            await CreatureCmd.Kill(creature);
            return;
        }
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), creature, amount, null);
    }

    private RelicPickOption PickOption(ModelId relicId)
    {
        var relic = SlottedRelicCatalog.RelicFormForDisplay(Player, relicId);
        var current = SlottedRelicTips.Merged(relic);
        var overclocked = current;
        if (SlottedRelicTips.Section(relic) is { } before &&
            SlottedRelicTips.Section(relic, previewDoubled: true) is { } after)
            overclocked = SlottedRelicTips.Merge(relic.HoverTip, UpgradePreviewText.Highlight(before, after));
        return new RelicPickOption(relic, [overclocked], [current], [overclocked]);
    }
}