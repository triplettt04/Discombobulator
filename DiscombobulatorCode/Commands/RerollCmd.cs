using BaseLib.Abstracts;
using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics.Rare;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class RerollCmd
{
    public static async Task Reroll(
        CardModel card,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool withoutSelection = false,
        bool keepInHand = false
    )
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return;

        RerollModifier? cardModifier = card.GetModifier<RerollModifier>();
        if (cardModifier == null)
            return;

        List<CardModel> cards = GetRerollCards(card, player, cardModifier, out var optionSources);
        if (cards.Count == 0)
            return;

        CardModel? chosenCard;
        bool wasRandom = withoutSelection || player.HasPower<OverusePower>();

        if (wasRandom)
            chosenCard = cards.ElementAt(player.PlayerRng.GetRng(PlayerRngType.Transformations).NextInt(cards.Count));
        else
        {
            chosenCard = await CardSelectCmd.FromChooseACardScreen(choiceContext, cards, player);
            Analytics.ModAnalytics.RerollOptionsShown(player, card, cards, chosenCard, optionSources);
        }
        
        if (chosenCard == null)
            return;

        await ContraptionAnim.Play(player, ContraptionAnim.Reroll, 0.5f);
        await CardPileCmd.RemoveFromCombat(card);
        if (card.DeckVersion != null)
            RerollQueueSingleton.RemoveFromDeck.Add(card.DeckVersion);
        
        if (keepInHand || player.Creature.HasPower<MagneticDicePower>())
            await CardPileCmd.Add(chosenCard, PileType.Hand);
        else
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(chosenCard, PileType.Discard), 1);

        //Add to removal/addition queue
        RerollQueueSingleton.AddToDeck.Add(chosenCard);
        RerollQueueSingleton.AddToDeck.Remove(card);

        if (ModCombatHistory.Rerolled(card, chosenCard, wasRandom, player, source) is { } entry)
            await DiscombobulatorHooks.AfterRerolled(choiceContext, entry);
    }

    public static async Task<CardModel?> RerollInto(PlayerChoiceContext choiceContext, CardModel card, 
        CardModel replacement, AbstractModel source)
    {
        await ContraptionAnim.Play(card.Owner, ContraptionAnim.Reroll, 0.5f);
        if (card.DeckVersion != null)
            RerollQueueSingleton.RemoveFromDeck.Add(card.DeckVersion);

        //Remove the old card
        RerollQueueSingleton.AddToDeck.Remove(card);

        CardPileAddResult? transformedCardResult = await CardCmd.Transform(card, replacement);
        if (transformedCardResult is not { success: true })
            return null;

        //Add to removal/addition queue
        RerollQueueSingleton.AddToDeck.Add(transformedCardResult.Value.cardAdded);
        var result = transformedCardResult.Value.cardAdded;
        if (card.Owner is { } player
            && ModCombatHistory.Rerolled(card, result, wasRandom: true, player, source, forced: true) is { } entry)
            await DiscombobulatorHooks.AfterRerolled(choiceContext, entry);
        return result;
    }

    /// <param name="optionSources">What changed how many options there are: Gardening Gloves, then each hook listener.</param>
    public static List<CardModel> GetRerollCards(
        CardModel card,
        Player player,
        RerollModifier cardModifier,
        out List<AbstractModel> optionSources)
    {
        optionSources = [];
        int baseOptions = cardModifier.CardSelection;
        if (player.Creature.GetPower<GardeningGlovesPower>() is { } gloves)
        {
            if (GardeningGlovesPower.Options != baseOptions)
                optionSources.Add(gloves);
            baseOptions = GardeningGlovesPower.Options;
        }
        int numCards = DiscombobulatorHooks.ModifyRerollOptions(player, card, baseOptions, out var optionModifiers);
        optionSources.AddRange(optionModifiers.Select(m => m.Model));
        List<CardModel> cards =
        [
            .. CardFactory.GetDistinctForCombat(
                player,
                player.Character.CardPool.GetUnlockedCards(
                        player.UnlockState,
                        player.RunState.CardMultiplayerConstraint)
                    .Union(player.Relics.Any(r => r is FluctuatingModule) ? ModelDb.CardPool<ColorlessCardPool>()
                        .GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint) : [])
                    .Where(c => c.Id != card.Id &&
                                cardModifier.Type == c.Type &&
                                cardModifier.Rarity == c.Rarity),
                numCards,
                player.RunState.Rng.CombatCardGeneration)
        ];

        if (cards.Count == 0)
            return cards;

        //Modify the cards to have reroll
        var cardOdds = new List<(CardRarity, CardType)>();
        CardRarity rarity;
        CardType cardType;
        for (int i = 0; i < Math.Min(numCards,cards.Count); i++)
        {
            rarity = GetRerollRarity(player, cardModifier.AllowedRarities);

            cardType = cardModifier.AllowedTypes.ElementAt(player.RunState.Rng.Niche.NextInt(cardModifier.AllowedTypes.Count));
            cardOdds.Add((rarity, cardType));
        }
        
        RerollModifier? rerollModifier;
        for(int i = 0; i < cards.Count; i++)
        {
            if(card.IsUpgraded)
                CardCmd.Upgrade(cards[i]);
            
            rerollModifier = GetOrAddRerollModifier(cards[i]);
            rerollModifier?.Intersect(cardModifier, cards[i], cardOdds[i].Item1, cardOdds[i].Item2);
        }

        return cards;
    }

    public static CardRarity GetRerollRarity(
        Player player,
        List<CardRarity> allowedRarities,
        CardRarityOddsType oddsType = CardRarityOddsType.EliteEncounter)
    {
        if (allowedRarities.Count == 1)
            return allowedRarities.First();

        CardRarity rarity;

        do
        {
            rarity = player.PlayerOdds.CardRarity.RollWithoutChangingFutureOdds(oddsType);
        } while (!allowedRarities.Contains(rarity));

        return rarity;
    }
    
    public static bool HasReroll(CardModel card) => card.GetModifier<RerollModifier>() != null;

    public static bool HasNaturalReroll(CardModel card) => card.DynamicVars.ContainsKey(RerollVar.Key);
    
    public static RerollModifier? GetOrAddRerollModifier(CardModel card)
    {
        if (card.GetModifier<RerollModifier>() is { } existing)
            return existing;

        CardModifier.AddModifier<RerollModifier>(card);
        return card.GetModifier<RerollModifier>();
    }

    public static async Task SelectRemoveReroll(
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
        RemoveRerollKeyword(card);
        RerollOverlay.RefreshOnTable(card);
    }

    private static void RemoveRerollKeyword(CardModel card)
    {
        if (card.IsMutable && card.Keywords.Contains(DiscombobulatorKeywords.Reroll))
            card.RemoveKeyword(DiscombobulatorKeywords.Reroll);
    }
    
    public static void DropStaleRerollKeyword(CardModel card)
    {
        if (!HasReroll(card))
            RemoveRerollKeyword(card);
    }
    
    public static async Task SelectAddRerollAndReroll(
        PlayerChoiceContext choiceContext,
        CardSelectorPrefs prefs,
        Func<CardModel, bool> filter,
        Player player,
        AbstractModel source,
        bool withoutSelection = false,
        CardType cardType = CardType.Attack,
        CardRarity cardRarity = CardRarity.Common
    )
    {
        CardModel? rerollCard = (await CardSelectCmd.FromHand(
            choiceContext,
            player,
            prefs,
            filter,
            source)).FirstOrDefault();

        if (rerollCard == null)
            return;
            
        AddReroll(rerollCard, cardType:cardType, cardRarity:cardRarity);
        await Reroll(rerollCard, choiceContext, player, source, withoutSelection, keepInHand: true);
    }

    public static void AddReroll(
        CardModel card, 
        CardType cardType = CardType.Attack,
        List<CardType>? allowedTypes = null,
        CardRarity cardRarity =  CardRarity.Common,
        List<CardRarity>? allowedRarities = null,
        decimal rerollAmount = 2)
    {
        if (!card.IsMutable)
            return;

        var rerollModifier = GetOrAddRerollModifier(card);
        if (rerollModifier == null)
            return;
        RerollOverlay.RefreshOnTable(card);
        
        rerollModifier.Type = cardType;
        if(allowedTypes != null)
            rerollModifier.AllowedTypes = [.. allowedTypes];
        rerollModifier.Rarity = cardRarity;
        if(allowedRarities != null)
            rerollModifier.AllowedRarities = [.. allowedRarities];
        rerollModifier.CardSelection = (int)rerollAmount;
        rerollModifier.RerollCard = card;

        ApplyRigging(card);
    }

    public static bool NotEternal(CardModel card) => !card.Keywords.Any(k => k is CardKeyword.Eternal);

    public static bool Playable(CardModel card) =>
        !card.Keywords.Any(k => k is CardKeyword.Unplayable or CardKeyword.Eternal);
    
    public static bool StatusOrCurse(CardModel card) => card.Type == CardType.Status || card.Type == CardType.Curse;
    
    public static async Task RemoveRerollFromDeck(CardModel card)
    {
        RerollModifier? cardModifier = card.GetModifier<RerollModifier>();
        if (cardModifier == null)
            return;

        CardModifier.DirectModifiers(card).Remove(cardModifier);
        RemoveRerollKeyword(card);
    }
    
    public static void ApplyRigging(CardModel card)
    {
        if (card.Owner?.Creature is not { } creature || !creature.HasPower<RiggedSystemPower>())
            return;

        RemoveCommon(card);
    }

    public static void RemoveCommon(CardModel card)
    {
        RerollModifier? modifier = card.GetModifier<RerollModifier>();
        if (modifier == null || card.Owner == null)
            return;

        if (!modifier.AllowedRarities.Contains(CardRarity.Common) ||
            modifier.AllowedRarities.All(r => r == CardRarity.Common))
            return;

        modifier.AllowedRarities.Remove(CardRarity.Common);
        if (modifier.Rarity == CardRarity.Common)
            modifier.Rarity = GetRerollRarity(card.Owner, modifier.AllowedRarities);

        if (card.Pile != null)
            NCard.FindOnTable(card)?.UpdateVisuals(card.Pile.Type, CardPreviewMode.Normal);
    }
}