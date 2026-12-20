using Discombobulator.DiscombobulatorCode.Cards.Token;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Events;

/// <summary>
/// Three levers, each a weighted gamble whose bad outcome gains 1 weight every time that lever is pulled:
/// Gold / Reroll / Scrap (3:1:1), Upgrade / HP loss (4:1, the HP loss also grows), Relic / Clumsy (1:3).
/// </summary>
public sealed class TheLever() : DiscombobulatorEvent("endless_conveyor")
{
    private const string GoldKey = "Gold";
    private const string HpLossKey = "HpLoss";
    private const string RerollTypeKey = "RerollType";
    private const string RerollRarityKey = "RerollRarity";

    private const string GoldChanceKey = "GoldChance";
    private const string RerollChanceKey = "RerollChance";
    private const string ScrapChanceKey = "ScrapChance";
    private const string UpgradeChanceKey = "UpgradeChance";
    private const string HurtChanceKey = "HurtChance";
    private const string RelicChanceKey = "RelicChance";
    private const string ClumsyChanceKey = "ClumsyChance";

    private const int Gold = 30;

    // Starting weights. The bad outcome of each lever gains BadWeightPerPull every time that lever is pulled.
    private const int GoldWeight = 3;
    private const int RerollWeight = 1;
    private const int ScrapWeightBase = 1;

    private const int UpgradeWeight = 3;
    private const int HurtWeightBase = 1;

    private const int RelicWeight = 2;
    private const int ClumsyWeightBase = 2;

    private const int BadWeightPerPull = 1;

    private const int HpLossBase = 3;
    private const int HpLossPerPull = 1;

    private enum Result { Gold, Reroll, Scrap, Upgrade, Hurt, Relic, Clumsy }

    private int _goldPulls;
    private int _upgradePulls;
    private int _relicPulls;

    private CardType _rerollType = CardType.Attack;
    private CardRarity _rerollRarity = CardRarity.Common;

    private bool Pulled => _goldPulls + _upgradePulls + _relicPulls > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(GoldKey, Gold),
        new DynamicVar(HpLossKey, HpLossBase),
        new StringVar(RerollTypeKey, nameof(CardType.Attack)),
        new StringVar(RerollRarityKey, nameof(CardRarity.Common)),
        new DynamicVar(GoldChanceKey, 0),
        new DynamicVar(RerollChanceKey, 0),
        new DynamicVar(ScrapChanceKey, 0),
        new DynamicVar(UpgradeChanceKey, 0),
        new DynamicVar(HurtChanceKey, 0),
        new DynamicVar(RelicChanceKey, 0),
        new DynamicVar(ClumsyChanceKey, 0)
    ];

    private int HpLoss => HpLossBase + HpLossPerPull * _upgradePulls;

    private List<CardModel> UpgradeCandidates() => Player.Deck.Cards.Where(c => c.IsUpgradable).ToList();

    private List<CardModel> RerollCandidates() =>
        Player.Deck.Cards
            .Where(c => c.Type is CardType.Attack or CardType.Skill && RerollCmd.Playable(c) && !RerollCmd.HasReroll(c))
            .ToList();

    private List<(Result Result, int Weight)> GoldLeverWeights()
    {
        var weights = new List<(Result, int)>
        {
            (Result.Gold, GoldWeight),
            (Result.Scrap, ScrapWeightBase + BadWeightPerPull * _goldPulls)
        };
        if (RerollCandidates().Count > 0)
            weights.Insert(1, (Result.Reroll, RerollWeight));
        return weights;
    }

    private List<(Result Result, int Weight)> UpgradeLeverWeights() =>
    [
        (Result.Upgrade, UpgradeWeight),
        (Result.Hurt, HurtWeightBase + BadWeightPerPull * _upgradePulls)
    ];

    private List<(Result Result, int Weight)> RelicLeverWeights() =>
    [
        (Result.Relic, RelicWeight),
        (Result.Clumsy, ClumsyWeightBase + BadWeightPerPull * _relicPulls)
    ];

    private static int Chance(List<(Result Result, int Weight)> weights, Result result)
    {
        int weight = weights.Where(w => w.Result == result).Sum(w => w.Weight);
        return (int)Math.Round(100m * weight / weights.Sum(w => w.Weight));
    }

    // Fixed analytics names, so renaming a Result doesn't split the data
    private static string AnalyticsLabel(Result result) => result switch
    {
        Result.Gold => "gold",
        Result.Reroll => "reroll",
        Result.Scrap => "scrap",
        Result.Upgrade => "upgrade",
        Result.Hurt => "hurt",
        Result.Relic => "relic",
        Result.Clumsy => "clumsy",
        _ => "unknown",
    };

    private Result Roll(List<(Result Result, int Weight)> weights, string lever)
    {
        var result = RollResult(weights);
        TallyPick(lever, AnalyticsLabel(result));
        return result;
    }

    private Result RollResult(List<(Result Result, int Weight)> weights)
    {
        int roll = Rng.NextInt(weights.Sum(w => w.Weight));
        foreach (var (result, weight) in weights)
        {
            if (roll < weight)
                return result;
            roll -= weight;
        }
        return weights[^1].Result;
    }

    private void RollNextReroll()
    {
        (_rerollType, _rerollRarity) = RollReroll(Rng);
        ((StringVar)DynamicVars[RerollTypeKey]).StringValue = _rerollType.ToString();
        ((StringVar)DynamicVars[RerollRarityKey]).StringValue = _rerollRarity.ToString();
    }

    private void UpdateChances()
    {
        var gold = GoldLeverWeights();
        DynamicVars[GoldChanceKey].BaseValue = Chance(gold, Result.Gold);
        DynamicVars[RerollChanceKey].BaseValue = Chance(gold, Result.Reroll);
        DynamicVars[ScrapChanceKey].BaseValue = Chance(gold, Result.Scrap);

        var upgrade = UpgradeLeverWeights();
        DynamicVars[UpgradeChanceKey].BaseValue = Chance(upgrade, Result.Upgrade);
        DynamicVars[HurtChanceKey].BaseValue = Chance(upgrade, Result.Hurt);

        var relic = RelicLeverWeights();
        DynamicVars[RelicChanceKey].BaseValue = Chance(relic, Result.Relic);
        DynamicVars[ClumsyChanceKey].BaseValue = Chance(relic, Result.Clumsy);

        DynamicVars[HpLossKey].BaseValue = HpLoss;
    }

    private IReadOnlyList<EventOption> LeverOptions()
    {
        UpdateChances();
        RollNextReroll();

        var goldLever = new EventOption(this, PullGoldLever,
            Options + (RerollCandidates().Count > 0 ? "GOLD_LEVER" : "GOLD_LEVER_NO_REROLL"),
            HoverTipFactory.FromCardWithCardHoverTips<Scrap>());

        var upgradeLever = UpgradeCandidates().Count > 0
            ? new EventOption(this, PullUpgradeLever, Options + "UPGRADE_LEVER").ThatDoesDamage(HpLoss)
            : new EventOption(this, null, Options + "UPGRADE_LEVER_LOCKED");

        return
        [
            goldLever,
            upgradeLever,
            new EventOption(this, PullRelicLever, Options + "RELIC_LEVER",
                HoverTipFactory.FromCardWithCardHoverTips<Clumsy>()),
            new EventOption(this, WalkAway, Options + "WALK_AWAY")
        ];
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LeverOptions();

    private async Task PullGoldLever()
    {
        var result = Roll(GoldLeverWeights(), "gold");
        _goldPulls++;

        if (Owner == null)
            return;

        switch (result)
        {
            case Result.Scrap:
            {
                var card = Player.RunState.CreateCard<Scrap>(Player);
                CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 2f);
                Continue(Page("SCRAP"));
                return;
            }
            case Result.Reroll:
            {
                var card = (await CardSelectCmd.FromDeckGeneric(
                    Owner,
                    new CardSelectorPrefs(CardSelectorPrefsExtension.RerollAsPrompt(_rerollType, _rerollRarity, true),
                        1),
                    c => RerollCandidates().Contains(c)
                )).FirstOrDefault();

                if (card == null)
                    return;
                
                RerollCmd.AddReroll(card, cardType: _rerollType, cardRarity: _rerollRarity);
                CardCmd.Preview(card, 2f, CardPreviewStyle.EventLayout);
                var rerollDescription = Page("REROLL");
                rerollDescription.Add("Card", card.Title);
                rerollDescription.Add(RerollTypeKey, _rerollType.ToString());
                rerollDescription.Add(RerollRarityKey, _rerollRarity.ToString());
                Continue(rerollDescription);
                return;
            }
            default:
            {
                await PlayerCmd.GainGold(Gold, Player);
                var description = Page("GOLD");
                description.Add(GoldKey, Gold);
                Continue(description);
                return;
            }
        }
    }

    private async Task PullUpgradeLever()
    {
        var result = Roll(UpgradeLeverWeights(), "upgrade");
        int hpLoss = HpLoss;
        _upgradePulls++;

        if (result == Result.Hurt)
        {
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Player.Creature, hpLoss,
                ValueProp.Unblockable | ValueProp.Unpowered, null, null);
            var hurtDescription = Page("HURT");
            hurtDescription.Add(HpLossKey, hpLoss);
            Continue(hurtDescription);
            return;
        }

        var card = Rng.NextItem(UpgradeCandidates())!;
        CardCmd.Upgrade(card, CardPreviewStyle.EventLayout);
        var description = Page("UPGRADE");
        description.Add("Card", card.Title);
        Continue(description);
    }

    private async Task PullRelicLever()
    {
        var result = Roll(RelicLeverWeights(), "relic");
        _relicPulls++;

        if (result == Result.Clumsy)
        {
            await CardPileCmd.AddCurseToDeck<Clumsy>(Player);
            var clumsyDescription = Page("CLUMSY");
            clumsyDescription.Add("Curse", ModelDb.Card<Clumsy>().Title);
            Continue(clumsyDescription);
            return;
        }

        var relic = RelicFactory.PullNextRelicFromFront(Player, Rng).ToMutable();
        await RelicCmd.Obtain(relic, Player);
        var description = Page("RELIC");
        description.Add("Relic", relic.Title);
        Continue(description);
    }

    private void Continue(LocString description)
    {
        if (Player.Creature.IsDead)
        {
            SetEventFinished(description);
            return;
        }

        SetEventState(description, LeverOptions());
    }

    private Task WalkAway()
    {
        SetEventFinished(Page(Pulled ? "WALK_AWAY_AFTER" : "WALK_AWAY"));
        return Task.CompletedTask;
    }
}
