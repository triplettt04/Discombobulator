using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class HighStakes() : DiscombobulatorEvent("welcome_to_wongos")
{
    public override bool IsAllowed(IRunState runState) =>
        HasDiscombobulator(runState) &&
        runState.Players.Any(p => p.Deck.Cards.Any(RerollCmd.HasReroll));

    private List<CardModel> RerollCards() => Player.Deck.Cards.Where(RerollCmd.HasReroll).ToList();

    private List<CardModel> DoubleDownCards() =>
        Player.Deck.Cards
            .Where(c => c.Type is CardType.Attack or CardType.Skill && RerollCmd.Playable(c))
            .ToList();

    private List<CardModel> FoldCards() => RerollCards().Where(c => c.IsRemovable).ToList();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>
        {
            RerollCards().Count > 0
                ? new EventOption(this, Refuse, Options + "REFUSE")
                : new EventOption(this, null, Options + "REFUSE_LOCKED"),
            DoubleDownCards().Count > 0
                ? new EventOption(this, DoubleDown, Options + "DOUBLE_DOWN")
                : new EventOption(this, null, Options + "DOUBLE_DOWN_LOCKED"),
            FoldCards().Count > 0
                ? new EventOption(this, Fold, Options + "FOLD")
                : new EventOption(this, null, Options + "FOLD_LOCKED"),
            new EventOption(this, Leave, Options + "LEAVE")
        };
        
        return options;
    }

    private async Task Refuse()
    {
        var cards = RerollCards();
        foreach (var card in cards)
            await RerollCmd.RemoveReroll(card);
        CardCmd.Preview(cards, 2f, CardPreviewStyle.EventLayout);

        SetEventFinished(Page("REFUSE"));
    }

    private Task DoubleDown()
    {
        var cards = DoubleDownCards();
        foreach (var card in cards)
        {
            var (type, rarity) = RollReroll(Rng);
            RerollCmd.AddReroll(card, cardType: type, cardRarity: rarity);
        }
        CardCmd.Preview(cards, 2f, CardPreviewStyle.EventLayout);

        SetEventFinished(Page("DOUBLE_DOWN"));
        return Task.CompletedTask;
    }

    private async Task Fold()
    {
        var card = (await CardSelectCmd.FromDeckGeneric(Player,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1),
            c => RerollCmd.HasReroll(c) && c.IsRemovable)).FirstOrDefault();
        if (card != null)
        {
            TallyPick("fold", card.Id);
            await CardPileCmd.RemoveFromDeck(card);
        }

        SetEventFinished(Page("FOLD"));
    }
}