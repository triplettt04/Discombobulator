using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Commands;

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
        RerollCmd.AddReroll(card, cardType, allowedTypes, cardRarity, allowedRarities, rerollAmount);
    }
    
    //Possibly see if we can make upgrades to the variable also affect the card modifier
}