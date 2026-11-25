using Discombobulator.DiscombobulatorCode.Cards.Token;
using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class TheLever() : DiscombobulatorEvent("endless_conveyor")
{
    private const string GoldKey = "Gold";
    private const string HpLossKey = "HpLoss";
    private const string HurtChanceKey = "HurtChance";
    private const string RerollTypeKey = "RerollType";
    private const string RerollRarityKey = "RerollRarity";

    private const int BaseWeight = 1;
    private const int HurtWeightPerPull = 1;

    private enum Result { Upgrade, Scrap, Reroll, Gold, Hurt }

    private int _pulls;

    private CardType _rerollType = CardType.Attack;
    private CardRarity _rerollRarity = CardRarity.Common;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(GoldKey, 30),
        new DynamicVar(HpLossKey, 6),
        new DynamicVar(HurtChanceKey, 20),
        new StringVar(RerollTypeKey, nameof(CardType.Attack)),
        new StringVar(RerollRarityKey, nameof(CardRarity.Common))
    ];

    private decimal Gold => DynamicVars[GoldKey].BaseValue;
    private decimal HpLoss => DynamicVars[HpLossKey].BaseValue;

    private List<CardModel> UpgradeCandidates() => Player.Deck.Cards.Where(c => c.IsUpgradable).ToList();

    private List<CardModel> RerollCandidates() =>
        Player.Deck.Cards
            .Where(c => c.Type is CardType.Attack or CardType.Skill && RerollCmd.PlayableNonReroll(c))
            .ToList();

    private List<(Result Result, int Weight)> Weights()
    {
        var weights = new List<(Result, int)>
        {
            (Result.Scrap, BaseWeight),
            (Result.Gold, BaseWeight),
            (Result.Hurt, BaseWeight + _pulls * HurtWeightPerPull)
        };
        if (UpgradeCandidates().Count > 0)
            weights.Add((Result.Upgrade, BaseWeight));
        if (RerollCandidates().Count > 0)
            weights.Add((Result.Reroll, BaseWeight));
        return weights;
    }

    private int HurtChance()
    {
        var weights = Weights();
        int hurt = weights.Where(w => w.Result == Result.Hurt).Sum(w => w.Weight);
        return (int)Math.Round(100m * hurt / weights.Sum(w => w.Weight));
    }

    private Result RollResult()
    {
        var weights = Weights();
        int roll = Rng.NextInt(weights.Sum(w => w.Weight));
        foreach (var (result, weight) in weights)
        {
            if (roll < weight)
                return result;
            roll -= weight;
        }
        return Result.Hurt;
    }

    private void RollNextReroll()
    {
        (_rerollType, _rerollRarity) = RollReroll(Rng);
        ((StringVar)DynamicVars[RerollTypeKey]).StringValue = _rerollType.ToString();
        ((StringVar)DynamicVars[RerollRarityKey]).StringValue = _rerollRarity.ToString();
    }

    private IReadOnlyList<EventOption> PullOptions(string pullKey)
    {
        DynamicVars[HurtChanceKey].BaseValue = HurtChance();
        RollNextReroll();
        return
        [
            new EventOption(this, Pull,
                    GetOptionTitle(Options + pullKey)!, GetOptionDescription(Options + "PULL")!,
                    Options + pullKey, HoverTipFactory.FromCardWithCardHoverTips<Scrap>())
                .ThatDoesDamage(HpLoss),
            new EventOption(this, WalkAway, Options + "WALK_AWAY")
        ];
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => PullOptions("PULL");

    private async Task Pull()
    {
        var result = RollResult();
        _pulls++;

        var description = Page(result.ToString().ToUpperInvariant());
        description.Add(GoldKey, Gold);
        description.Add(HpLossKey, HpLoss);
        description.Add(RerollTypeKey, _rerollType.ToString());
        description.Add(RerollRarityKey, _rerollRarity.ToString());
        switch (result)
        {
            case Result.Upgrade:
            {
                var card = Rng.NextItem(UpgradeCandidates())!;
                CardCmd.Upgrade(card, CardPreviewStyle.EventLayout);
                description.Add("Card", card.Title);
                break;
            }
            case Result.Scrap:
            {
                var scrap = Player.RunState.CreateCard<Scrap>(Player);
                CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(scrap, PileType.Deck), 2f);
                break;
            }
            case Result.Reroll:
            {
                var card = Rng.NextItem(RerollCandidates())!;
                RerollCmd.AddReroll(card, cardType: _rerollType, cardRarity: _rerollRarity);
                CardCmd.Preview(card, 2f, CardPreviewStyle.EventLayout);
                description.Add("Card", card.Title);
                break;
            }
            case Result.Gold:
                await PlayerCmd.GainGold(Gold, Player);
                break;
            case Result.Hurt:
                await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Player.Creature, HpLoss,
                    ValueProp.Unblockable | ValueProp.Unpowered, null, null);
                break;
        }

        if (Player.Creature.IsDead)
        {
            SetEventFinished(description);
            return;
        }

        SetEventState(description, PullOptions("PULL_AGAIN"));
    }

    private Task WalkAway()
    {
        SetEventFinished(Page(_pulls == 0 ? "WALK_AWAY" : "WALK_AWAY_AFTER"));
        return Task.CompletedTask;
    }
}