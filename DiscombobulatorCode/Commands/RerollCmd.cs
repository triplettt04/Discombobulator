using BaseLib.Abstracts;
using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Odds;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class RerollCmd
{
    public static async Task Reroll(
        CardModel card,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source
    )
    {
        RerollModifier? cardModifier = card.GetModifier<RerollModifier>();
        if (cardModifier == null)
            return;
        
        List<CardModel> cards = GetRerollCards(card, player, cardModifier);
        
        CardModel? chosenCard = await CardSelectCmd.FromChooseACardScreen(choiceContext, cards, player);
        if (chosenCard == null)
            return;
        
        await CardPileCmd.RemoveFromCombat(card);
        if (card.DeckVersion != null)
            RerollQueueSingleton.RemoveFromDeck.Add(card.DeckVersion);
        
        //Add to discard pile
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(chosenCard, PileType.Discard), 1);

        //Add to removal/addition queue
        RerollQueueSingleton.AddToDeck.Add(chosenCard);
        RerollQueueSingleton.AddToDeck.Remove(card);
    }

    public static List<CardModel> GetRerollCards(
        CardModel card,
        Player player,
        RerollModifier cardModifier)
    {
        List<CardModel> cards =
        [
            .. CardFactory.GetDistinctForCombat(
                player,
                player.Character.CardPool.GetUnlockedCards(
                        player.UnlockState,
                        player.RunState.CardMultiplayerConstraint)
                    .Union(player.Creature.HasPower<FluctuatingPower>() ? ModelDb.CardPool<ColorlessCardPool>().AllCards : [])
                    .Where(c => cardModifier.Type == c.Type &&
                                cardModifier.Rarity == c.Rarity),
                cardModifier.CardSelection,
                player.RunState.Rng.CombatCardGeneration)
        ];

        if (cards.Count == 0)
            return cards;

        //Modify the cards to have reroll
        var cardOdds = new List<(CardRarity, CardType)>();
        CardRarity rarity;
        CardType cardType;
        for (int i = 0; i < cardModifier.CardSelection; i++)
        {
            rarity = GetRerollRarity(player, cardModifier.AllowedRarities);

            cardType = cardModifier.AllowedTypes.ElementAt(player.RunState.Rng.Niche.NextInt(cardModifier.AllowedTypes.Count));
            cardOdds.Add((rarity, cardType));
        }
        
        RerollModifier? rerollModifier;
        for(int i = 0; i < cardModifier.CardSelection; i++)
        {
            //Bug where the upgrade doesn't work
            if(card.IsUpgraded)
                CardCmd.Upgrade(cards[i]);
            
            rerollModifier = cards[i].GetModifier<RerollModifier>();
            if (rerollModifier == null)
            {
                CardModifier.AddModifier<RerollModifier>(cards[i]);
                rerollModifier = cards[i].GetModifier<RerollModifier>();
            }
            rerollModifier.Intersect(cardModifier, cards[i], cardOdds[i].Item1, cardOdds[i].Item2);
        }

        return cards;
    }

    public static CardRarity GetRerollRarity(
        Player player,
        List<CardRarity> allowedRarities,
        CardRarityOddsType oddsType = CardRarityOddsType.RegularEncounter)
    {
        List<float> odds = [];
        float total = 0, tmp = 0;
        foreach (var r in allowedRarities)
        {
            tmp = CardRarityOdds.GetBaseOdds(oddsType, r);
            odds.Add(tmp);
            total += tmp;
        }

        float rng = player.RunState.Rng.Niche.NextFloat(total);
        tmp = 0;
        for (int i = 0; i < allowedRarities.Count; i++)
        {
            tmp += odds[i];
            if (tmp >= rng)
                return allowedRarities[i];
        }

        return allowedRarities[0];
    }
    
    public static bool HasReroll(CardModel card) => card.GetModifier<RerollModifier>() != null;

    public static async Task SelectRemoveReroll(
        CardModel card,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source
    )
    {
        CardModel? rerollCard = (await CardSelectCmd.FromHand(
            choiceContext,
            player,
            new CardSelectorPrefs(
                CardSelectorPrefsExtension.RerollRemoveSelectionPrompt,
                1),
            HasReroll,
            source))?.FirstOrDefault();

        if (rerollCard == null)
            return;
        
        await RemoveReroll(rerollCard);
        
        if(rerollCard.DeckVersion != null)
            await RemoveReroll(rerollCard.DeckVersion);
    }

    public static async Task RemoveReroll(CardModel card)
    {
        RerollModifier? cardModifier = card.GetModifier<RerollModifier>();
        if (cardModifier == null)
            return;

        CardModifier.RemoveModifier(card, cardModifier);
        NCard.FindOnTable(card)?.ReloadOverlay();
    }

    public static void AddReroll(
        CardModel card, 
        CardType cardType = CardType.Attack,
        List<CardType>? allowedTypes = null,
        CardRarity cardRarity =  CardRarity.Common,
        List<CardRarity>? allowedRarities = null,
        decimal rerollAmount = 2)
    {
        CardModifier.AddModifier<RerollModifier>(card);
        var rerollModifier = card.GetModifier<RerollModifier>();
        if (rerollModifier == null)
            return;
        
        rerollModifier.Type = cardType;
        if(allowedTypes != null)
            rerollModifier.AllowedTypes = [.. allowedTypes];
        rerollModifier.Rarity = cardRarity;
        if(allowedRarities != null)
            rerollModifier.AllowedRarities = [.. allowedRarities];
        rerollModifier.CardSelection = (int)rerollAmount;
        rerollModifier.RerollCard = card;
    }

    public static bool PlayableNonReroll(CardModel card) => !card.Keywords.Contains(CardKeyword.Unplayable) &&
                                                            card.GetModifier<RerollModifier>() == null;
    
    public static async Task RemoveRerollFromDeck(CardModel card)
    {
        RerollModifier? cardModifier = card.GetModifier<RerollModifier>();
        if (cardModifier == null)
            return;

        CardModifier.DirectModifiers(card).Remove(cardModifier);
    }

    public static async Task RemoveCommon(CardModel card)
    {
        RerollModifier? modifier = card.GetModifier<RerollModifier>();
        if (modifier != null)
        {
            modifier.AllowedRarities.Remove(CardRarity.Common);
            if (modifier.Rarity == CardRarity.Common)
                modifier.Rarity = CardRarity.Uncommon;
        }
    }
}