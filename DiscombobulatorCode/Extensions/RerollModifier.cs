using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Extensions;

public class RerollModifier : CardModifier
{
    //TODO: Might need to differentiate between cards with reroll that are in the deck and those without
    // ie. use card.DeckVersion == null ?
    // Need a visual
    public int CardSelection = 2;
    
    private CardModel? _rerollCard;

    public CardModel? RerollCard
    {
        get => _rerollCard;
        set
        {
            _rerollCard = value;
            _rerollCard.AddKeyword(DiscombobulatorKeywords.Reroll);
        }
    }

    private List<CardType> _allowedTypes = new List<CardType> 
    {
        CardType.Attack,
        CardType.Skill
    };

    public List<CardType> AllowedTypes
    {
        get => _allowedTypes;
        set => _allowedTypes = new List<CardType>(value);
    }

    public CardType Type = CardType.Attack;
    
    private List<CardRarity> _allowedRarities = new List<CardRarity>
    {
        CardRarity.Common,
        CardRarity.Uncommon,
        CardRarity.Rare
    };

    public List<CardRarity> AllowedRarities
    {
        get => _allowedRarities;
        set => _allowedRarities = new List<CardRarity>(value);
    }

    public CardRarity Rarity = CardRarity.Common;

    public void Intersect(RerollModifier modifier, CardModel card, CardRarity rarity, CardType type)
    {
        // Log.Info("Current card " + RerollCard.Title);
        // foreach (var r in AllowedRarities)
        // {
        //     Log.Info(r.ToString());
        // }
        // Log.Info("New card " + card.Title);
        // foreach (var r in modifier.AllowedRarities)
        // {
        //     Log.Info(r.ToString());
        // }
        AllowedRarities = AllowedRarities.Intersect(modifier.AllowedRarities).ToList();
        // Log.Info("After intersection " + RerollCard.Title);
        // foreach (var r in AllowedRarities)
        // {
        //     Log.Info(r.ToString());
        // }
        if (AllowedRarities.Contains(rarity))
            Rarity = rarity;
        else
            Rarity = RerollCmd.GetRerollRarity(card.Owner, AllowedRarities);
            
        AllowedTypes = AllowedTypes.Intersect(modifier.AllowedTypes).ToList();
        if (AllowedTypes.Contains(type))
            Type = type;
        else
            Type = AllowedTypes.ElementAt(card.Owner.RunState.Rng.Niche.NextInt(AllowedTypes.Count));
        
        RerollCard = card;
        CardSelection = modifier.CardSelection;
    }

    public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Log.Info("Card Played hook: " + cardPlay.Card.Title);
        Log.Info("Card in modifier: " + RerollCard);
        await RerollCmd.Reroll(cardPlay.Card, choiceContext, cardPlay.Player, cardPlay.Card);
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        foreach (CardModel c in RerollQueueSingleton.AddToDeck)
        {
            CardPileCmd.Add(RerollCard.RunState.CloneCard(c), PileType.Deck);
        }
        foreach (CardModel c in RerollQueueSingleton.RemoveFromDeck)
        {
            CardPileCmd.RemoveFromDeck(c, false);
        }

        RerollQueueSingleton.AddToDeck = [];
        RerollQueueSingleton.RemoveFromDeck = [];
    }
}