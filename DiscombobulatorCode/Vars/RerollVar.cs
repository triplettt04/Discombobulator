using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Vars;

public class RerollVar : DynamicVar
{
    public const string Key = "Reroll";

    // Defaults for the RerollModifier; also used to describe canonical cards, which can't hold the modifier.
    public CardType Type { get; }
    public CardRarity Rarity { get; }
    private readonly List<CardType>? _allowedTypes;
    private readonly List<CardRarity>? _allowedRarities;

    public RerollVar(
        CardType cardType = CardType.Attack,
        List<CardType>? allowedTypes = null,
        CardRarity cardRarity =  CardRarity.Common,
        List<CardRarity>? allowedRarities = null,
        decimal rerollAmount = 2)
        : base(Key, rerollAmount)
    {
        Type = cardType;
        Rarity = cardRarity;
        _allowedTypes = allowedTypes;
        _allowedRarities = allowedRarities;
    }

    public override void SetOwner(AbstractModel owner)
    {
        bool isNewCard = _owner == null || !_owner.IsMutable;
        base.SetOwner(owner);

        if (isNewCard && owner is CardModel { IsMutable: true } card)
            RerollCmd.AddReroll(card, Type, _allowedTypes, Rarity, _allowedRarities, BaseValue);
    }
}
