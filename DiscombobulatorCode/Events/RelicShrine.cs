using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.Patches;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Events;

/// <summary>
/// Pick an offering size, then what kind of relic you seek, then what to offer. The relic itself is only rolled once
/// the offering is paid: the choices just narrow the pool (see <see cref="RelicShrinePools"/>).
/// </summary>
public sealed class RelicShrine() : DiscombobulatorEvent("shrine_of_the_warlord")
{
    private enum OfferingSize
    {
        Small = 0,
        Medium = 1,
        Large = 2
    }

    private enum Boon
    {
        Random,
        Offense,
        Defense,
        Resources,
        Energy,
        Rare
    }

    private enum Offering
    {
        Blood,
        Loyalty,
        Possessions,
        Riches
    }

    private static readonly decimal[] HpLossPercentage = [0.15m, 0.25m, 0.35m];
    private static readonly decimal[] MaxHpLossPercentage = [0.10m, 0.20m, 0.30m];
    private static readonly int[] GoldLoss = [100, 200, 300];

    /// <summary> The rarities of slotted relic each offering size accepts. </summary>
    private static readonly RelicRarity[][] SlottedRelicRarities =
    [
        [RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare, RelicRarity.Event, RelicRarity.Shop],
        [RelicRarity.Uncommon, RelicRarity.Rare],
        [RelicRarity.Rare]
    ];

    private const string BloodKey = "Blood";
    private const string MaxHpKey = "MaxHp";
    private const string GoldKey = "Gold";
    private const string SlottedKey = "Slotted";
    private const string RelicKey = "Relic";
    private const string OfferingKey = "Offering";
    private const string RequirementKey = "SlottedRequirement";

    private string OfferOptions => Key + ".pages.OFFER.options.";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new(this, () => ShowOffer(OfferingSize.Small, Boon.Random), Options + "SMALL_OFFERING"),
        new(this, ShowMedium, Options + "MEDIUM_OFFERING"),
        new(this, ShowLarge, Options + "LARGE_OFFERING")
    ];

    private Task ShowInitial()
    {
        SetEventState(InitialDescription, GenerateInitialOptions());
        return Task.CompletedTask;
    }

    /// <summary> "That is... sufficient. What do you seek?" </summary>
    private Task ShowMedium()
    {
        string options = Key + ".pages.MEDIUM.options.";
        SetEventState(Page("MEDIUM"),
        [
            new EventOption(this, () => ShowOffer(OfferingSize.Medium, Boon.Offense), options + "OFFENSE"),
            new EventOption(this, () => ShowOffer(OfferingSize.Medium, Boon.Defense), options + "DEFENSE"),
            new EventOption(this, () => ShowOffer(OfferingSize.Medium, Boon.Resources), options + "RESOURCES"),
            new EventOption(this, ShowInitial, options + "BACK")
        ]);
        return Task.CompletedTask;
    }

    /// <summary> "Yes! A mighty offering for a mightier shrine." </summary>
    private Task ShowLarge()
    {
        string options = Key + ".pages.LARGE.options.";
        SetEventState(Page("LARGE"),
        [
            new EventOption(this, () => ShowOffer(OfferingSize.Large, Boon.Energy), options + "ENERGY"),
            new EventOption(this, () => ShowOffer(OfferingSize.Large, Boon.Rare), options + "RARE"),
            new EventOption(this, ShowInitial, options + "BACK")
        ]);
        return Task.CompletedTask;
    }

    /// <summary> Only this many offerings fit on screen alongside the Back option. </summary>
    private const int MaxOfferingsShown = 3;

    /// <summary>
    /// Choose what to offer. Shows up to <see cref="MaxOfferingsShown"/> offerings: the ones the player can make come
    /// first, and locked ones only fill the remaining spots. Shown offerings keep their usual order.
    /// </summary>
    private Task ShowOffer(OfferingSize size, Boon boon)
    {
        int blood = BloodCost(size);
        int maxHp = MaxHpCost(size);
        int gold = GoldLoss[(int)size];

        // In display order. Each one is either available or locked.
        var offerings = new List<EventOption>
        {
            Player.Creature.CurrentHp > blood
                ? OfferOption("BLOOD", () => Offer(size, boon, Offering.Blood), blood: blood).ThatDoesDamage(blood)
                : OfferOption("BLOOD_LOCKED", null, blood: blood),
            OfferOption("LOYALTY", () => Offer(size, boon, Offering.Loyalty), maxHp: maxHp)
                    .ThatDecreasesMaxHp(maxHp),
            Possessions(size).Count > 0
                ? OfferOption("POSSESSIONS", () => OfferPossessions(size, boon), size: size)
                : OfferOption("POSSESSIONS_LOCKED", null, size: size),
            Player.Gold >= gold
                ? OfferOption("RICHES", () => Offer(size, boon, Offering.Riches), gold: gold)
                : OfferOption("RICHES_LOCKED", null, gold: gold)
        };

        var shown = offerings.Where(o => !o.IsLocked)
            .Concat(offerings.Where(o => o.IsLocked))
            .Take(MaxOfferingsShown)
            .ToHashSet();
        var options = offerings.Where(shown.Contains).ToList();

        options.Add(new EventOption(this, size switch
        {
            OfferingSize.Medium => ShowMedium,
            OfferingSize.Large => ShowLarge,
            _ => ShowInitial
        }, OfferOptions + "BACK"));

        SetEventState(Page("OFFER_" + size.ToString().ToUpperInvariant()), options);
        return Task.CompletedTask;
    }

    private EventOption OfferOption(string name, Func<Task>? onChosen, int blood = 0, int maxHp = 0, int gold = 0,
        OfferingSize size = OfferingSize.Small)
    {
        string textKey = OfferOptions + name;
        var title = GetOptionTitle(textKey) ?? throw new InvalidOperationException($"Title for {textKey} not found!");
        var description = GetOptionDescription(textKey) ??
                          throw new InvalidOperationException($"Description for {textKey} not found!");

        description.Add(BloodKey, blood);
        description.Add(MaxHpKey, maxHp);
        description.Add(GoldKey, gold);
        description.Add(RequirementKey, SlottedRequirement(size));
        return new EventOption(this, onChosen, title, description, textKey, []);
    }

    private int BloodCost(OfferingSize size) =>
        (int)Math.Ceiling(Player.Creature.MaxHp * HpLossPercentage[(int)size]);

    private int MaxHpCost(OfferingSize size) =>
        (int)Math.Ceiling(Player.Creature.MaxHp * MaxHpLossPercentage[(int)size]);

    /// <summary> The slotted relics this offering size accepts, in slot order. </summary>
    private List<ModelId> Possessions(OfferingSize size)
    {
        var rarities = SlottedRelicRarities[(int)size];
        return SlottedRelicCatalog.SlottedIds(Player)
            .Where(id => rarities.Contains(ModelDb.GetById<RelicModel>(id).Rarity))
            .Distinct()
            .ToList();
    }

    private string SlottedTitle(ModelId relicId)
    {
        var title = ModelDb.GetById<RelicModel>(relicId).Title;
        return (SlottedRelicUpgrades.Level(Player, relicId) > 0 ? RelicUpgradeTitlePatch.Upgraded(title) : title)
            .GetFormattedText();
    }

    /// <summary> Pick which slotted relic to give up. Backing out of the picker returns to the offer page. </summary>
    private async Task OfferPossessions(OfferingSize size, Boon boon)
    {
        var candidates = Possessions(size);
        int? index = await ChooseIndex(Player, () => RelicPickScreen.Show(
            candidates.Select(PickOption).ToList(),
            PossessionsPrompt(size),
            preview: false));

        if (index is not { } i || i < 0 || i >= candidates.Count)
        {
            await ShowOffer(size, boon);
            return;
        }

        await Offer(size, boon, Offering.Possessions, candidates[i]);
    }

    private LocString PossessionsPrompt(OfferingSize size)
    {
        var prompt = new LocString("events", $"{Key}.possessionsPrompt");
        prompt.Add(RequirementKey, SlottedRequirement(size));
        return prompt;
    }

    /// <summary> "a Rare Slotted relic", etc.: which slotted relics this offering size accepts. </summary>
    private string SlottedRequirement(OfferingSize size) =>
        L10NLookup($"{Key}.slottedRequirement.{size.ToString().ToUpperInvariant()}").GetFormattedText();

    /// <summary> The relic as it is now. The picker runs without its upgrade preview, so only the grid tip shows. </summary>
    private RelicPickOption PickOption(ModelId relicId)
    {
        var relic = SlottedRelicCatalog.RelicFormForDisplay(Player, relicId);
        var tip = SlottedRelicTips.Merged(relic);
        return new RelicPickOption(relic, [tip], [tip], []);
    }

    private async Task Offer(OfferingSize size, Boon boon, Offering offering, ModelId? possession = null)
    {
        var flavor = Page(offering.ToString().ToUpperInvariant());
        int upgradeLevel = 0;

        switch (offering)
        {
            case Offering.Blood:
                await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Player.Creature, BloodCost(size),
                    ValueProp.Unblockable | ValueProp.Unpowered, null, null);
                break;

            case Offering.Loyalty:
                await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Player.Creature, MaxHpCost(size), null);
                break;

            case Offering.Possessions:
                var slotted = possession!;
                flavor.Add(SlottedKey, SlottedTitle(slotted));
                // An upgraded relic offered up makes the reward upgraded too.
                upgradeLevel = SlottedRelicUpgrades.Level(Player, slotted);
                RemoveSlotted(slotted);
                TallyPick("offered", slotted);
                break;

            case Offering.Riches:
                flavor.Add(GoldKey, GoldLoss[(int)size]);
                await PlayerCmd.LoseGold(GoldLoss[(int)size], Player, GoldLossType.Spent);
                break;
        }

        TallyPick("offering", $"{size}_{boon}_{offering}".ToLowerInvariant());

        var relic = RollReward(boon).ToMutable();
        for (int i = 0; i < upgradeLevel && RelicUpgrades.Upgrade(relic, recordAnalytics: false); i++) { }
        relic = await RelicCmd.Obtain(relic, Player);
        await RelicUpgrades.RunUpgradeEffects(relic);
        TallyPick("reward", relic.Id);

        var description = Page("RESULT");
        description.Add(OfferingKey, flavor.GetFormattedText());
        description.Add(RelicKey, relic.Title.GetFormattedText());
        SetEventFinished(description);
    }

    private void RemoveSlotted(ModelId relicId)
    {
        SlottedRelicUpgrades.SetLevel(Player, relicId, 0);
        RelicUpgrades.ClearSlottedEffects(Player, relicId);
        var ids = SlottedRelicCatalog.SlottedIds(Player);
        ids.Remove(relicId);
        SlottedRelicsSpire.SlottedRelics[Player] = ids;
    }

    private RelicModel RollReward(Boon boon)
    {
        switch (boon)
        {
            case Boon.Offense:
                return PullFiltered(RelicShrinePools.Offense);
            case Boon.Defense:
                return PullFiltered(RelicShrinePools.Defense);
            case Boon.Resources:
                return PullFiltered(RelicShrinePools.Resources);
            case Boon.Energy:
                var owned = Player.Relics.Select(r => r.Id).Concat(SlottedRelicCatalog.SlottedIds(Player)).ToHashSet();
                var energy = RelicShrinePools.Energy
                    .Where(id => !owned.Contains(id))
                    .Select(ModelDb.GetById<RelicModel>)
                    .Where(r => r.IsAllowed(Player.RunState))
                    .OrderBy(r => r.Id.Entry)
                    .ToList();
                return energy.Count > 0
                    ? energy[Rng.NextInt(energy.Count)]
                    : RelicFactory.PullNextRelicFromFront(Player, RelicRarity.Rare);
            case Boon.Rare:
                return RelicFactory.PullNextRelicFromFront(Player, RelicRarity.Rare);
            default:
                return RelicFactory.PullNextRelicFromFront(Player, RelicFactory.RollRarity(Rng));
        }
    }

    /// <summary>
    /// A relic from the normal pool limited to <paramref name="pool"/>, every relic still available equally likely
    /// (no rarity roll). It's pulled like any other reward, so it won't show up again this run. With nothing left in
    /// the pool at all, any relic will do.
    /// </summary>
    private RelicModel PullFiltered(HashSet<ModelId> pool)
    {
        var available = pool
            .Select(ModelDb.GetById<RelicModel>)
            .Where(r => Player.RelicGrabBag.Contains(r) && r.IsAllowed(Player.RunState))
            .OrderBy(r => r.Id.Entry)
            .ToList();

        if (available.Count == 0)
            return RelicFactory.PullNextRelicFromFront(Player, RelicFactory.RollRarity(Rng));

        var chosen = available[Rng.NextInt(available.Count)];
        return RelicFactory.PullNextRelicFromFront(Player, chosen.Rarity, r => r.Id == chosen.Id);
    }
}
