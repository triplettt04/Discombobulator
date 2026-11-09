using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.GameInfo.Objects;

namespace Discombobulator.DiscombobulatorCode.Extensions;

public class RerollVar : DynamicVar
{
    public const string Key = "Reroll";
    
    public RerollVar(
        CardModel card, 
        CardType cardType = CardType.Attack,
        List<CardType>? allowedTypes = null,
        CardRarity cardRarity =  CardRarity.Common,
        List<CardRarity>? allowedRarities = null,
        decimal rerollAmount = 2) 
        : base("Reroll", rerollAmount)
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
    
    //Possibly see if we can make upgrades to the variable also affect the card modifier
}