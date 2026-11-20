using BaseLib.Abstracts;
using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Commands;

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
            _rerollCard?.AddKeyword(DiscombobulatorKeywords.Reroll);
        }
    }

    private List<CardType> _allowedTypes =
    [
        CardType.Attack,
        CardType.Skill
    ];

    public List<CardType> AllowedTypes
    {
        get => _allowedTypes;
        set => _allowedTypes = [.. value];
    }

    public CardType Type = CardType.Attack;
    
    private List<CardRarity> _allowedRarities =
    [
        CardRarity.Common,
        CardRarity.Uncommon,
        CardRarity.Rare
    ];

    public List<CardRarity> AllowedRarities
    {
        get => _allowedRarities;
        set => _allowedRarities = [.. value];
    }

    public CardRarity Rarity = CardRarity.Common;

    public void Intersect(RerollModifier modifier, CardModel card, CardRarity rarity, CardType type)
    {
        AllowedRarities = [.. AllowedRarities.Intersect(modifier.AllowedRarities)];
        Rarity = AllowedRarities.Contains(rarity) ? rarity: RerollCmd.GetRerollRarity(card.Owner, AllowedRarities);
            
        AllowedTypes = [.. AllowedTypes.Intersect(modifier.AllowedTypes)];
        Type = AllowedTypes.Contains(type) ? type : AllowedTypes.ElementAt(card.Owner.RunState.Rng.Niche.NextInt(AllowedTypes.Count));
        
        RerollCard = card;
        CardSelection = modifier.CardSelection;
    }
    
    private const string SaveType = "RerollType";
    private const string SaveRarity = "RerollRarity";
    private const string SaveAllowedTypes = "RerollAllowedTypes";
    private const string SaveAllowedRarities = "RerollAllowedRarities";
    private const string SaveCardSelection = "RerollCardSelection";

    public override void StoreSaveData(ModifierSave save)
    {
        save.IntProperties ??= [];
        save.IntProperties[SaveType] = (int)Type;
        save.IntProperties[SaveRarity] = (int)Rarity;
        save.IntProperties[SaveAllowedTypes] = ToMask(AllowedTypes);
        save.IntProperties[SaveAllowedRarities] = ToMask(AllowedRarities);
        save.IntProperties[SaveCardSelection] = CardSelection;
    }

    public override void LoadSaveData(ModifierSave save)
    {
        if (save.IntProperties is { } props && props.ContainsKey(SaveRarity))
        {
            Type = (CardType)props[SaveType];
            Rarity = (CardRarity)props[SaveRarity];
            AllowedTypes = FromMask<CardType>(props[SaveAllowedTypes]);
            AllowedRarities = FromMask<CardRarity>(props[SaveAllowedRarities]);
            CardSelection = props[SaveCardSelection];
        }

        if (Owner != null)
            RerollCard = Owner;
    }

    private static int ToMask<T>(IEnumerable<T> values) where T : Enum =>
        values.Aggregate(0, (mask, v) => mask | (1 << Convert.ToInt32(v)));

    private static List<T> FromMask<T>(int mask) where T : struct, Enum =>
        Enum.GetValues<T>().Where(v => (mask & (1 << Convert.ToInt32(v))) != 0).ToList();

    public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await RerollCmd.Reroll(cardPlay.Card, choiceContext, cardPlay.Player, cardPlay.Card);
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        foreach (CardModel c in RerollQueueSingleton.AddToDeck)
        {
            if(RerollCard != null && RerollCard.RunState != null)
                await CardPileCmd.Add(RerollCard.RunState.CloneCard(c), PileType.Deck);
        }
        foreach (CardModel c in RerollQueueSingleton.RemoveFromDeck)
        {
            await CardPileCmd.RemoveFromDeck(c, false);
        }

        RerollQueueSingleton.AddToDeck = [];
        RerollQueueSingleton.RemoveFromDeck = [];
    }
}