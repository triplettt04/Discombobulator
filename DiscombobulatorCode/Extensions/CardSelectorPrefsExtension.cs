using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Extensions;

public static class CardSelectorPrefsExtension
{
    public static LocString TransferDamageSelectionPrompt => new LocString("card_selection", "TO_TRANSFER_DAMAGE");
    
    public static LocString TransferBlockSelectionPrompt => new LocString("card_selection", "TO_TRANSFER_BLOCK");

    public static LocString TransferDamageFromSelectionPrompt(bool local = true)
    {
        var prompt = new LocString("card_selection", "TO_TRANSFER_DAMAGE_FROM");
        prompt.Add("isLocal", local);
        return prompt;
    }

    public static LocString TransferBlockFromSelectionPrompt => new LocString("card_selection", "TO_TRANSFER_BLOCK_FROM");

    public static LocString TransferSelectionPrompt(AbstractModel source, bool isDamage,
        TransferSelectionKind kind = TransferSelectionKind.FromTo)
    {
        LocString prompt = kind == TransferSelectionKind.From
            ? isDamage ? TransferDamageFromSelectionPrompt() : TransferBlockFromSelectionPrompt
            : isDamage ? TransferDamageSelectionPrompt : TransferBlockSelectionPrompt;
        
        if (source is CardModel)
        {
            prompt.Add(((CardModel)source).DynamicVars[TransferVar.Key]);
        }
        else if (source is DiscombobulatorPower)
        {
            prompt.Add(new TransferVar(((DiscombobulatorPower)source).Amount));
        }

        return prompt;
    }
    
    public static LocString TransferEnergyPrompt(int amount)
    {
        LocString prompt = new LocString("card_selection", "TO_TRANSFER_ENERGY");
        prompt.Add("EnergyTransfer", amount);

        return prompt;
    }
    
    public static LocString RerollSelectionPrompt => new LocString("card_selection", "TO_REROLL");
    
    public static LocString RerollRemoveSelectionPrompt => new LocString("card_selection", "TO_REROLL_REMOVE");
    
    public static LocString RerollCurseStatusPrompt => new LocString("card_selection", "TO_REROLL_CURSE_STATUS");
    
    public static LocString RerollClumsyPrompt => new LocString("card_selection", "TO_REROLL_CLUMSY");
    
    public static LocString ExhaustDiscardPrompt => new LocString("card_selection", "TO_EXHAUST");

    public static LocString SiphonSelectionPrompt(decimal remaining)
    {
        var prompt = new LocString("card_selection", "TO_SIPHON");
        prompt.Add(new SiphonVar(remaining));
        return prompt;
    }

    public static LocString CooldownSelectionPrompt(decimal amount, CooldownType type)
    {
        var prompt = new LocString("card_selection",
            type == CooldownType.Max ? "TO_REDUCE_MAX_COOLDOWN" : "TO_REDUCE_COOLDOWN");
        prompt.Add(new CooldownVar(amount));
        return prompt;
    }
}