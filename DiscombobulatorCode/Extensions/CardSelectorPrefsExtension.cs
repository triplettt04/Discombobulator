using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Discombobulator.DiscombobulatorCode.Vars;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Extensions;

public static class CardSelectorPrefsExtension
{
    private static LocString TransferPrompt(string key, bool transferAll)
    {
        var prompt = new LocString("card_selection", key);
        prompt.Add("TransferAll", transferAll);
        return prompt;
    }

    public static LocString TransferDamageSelectionPrompt(bool transferAll = false) =>
        TransferPrompt("TO_TRANSFER_DAMAGE", transferAll);

    public static LocString TransferBlockSelectionPrompt(bool transferAll = false) =>
        TransferPrompt("TO_TRANSFER_BLOCK", transferAll);

    public static LocString TransferDamageFromSelectionPrompt(bool local = true, bool transferAll = false, bool allPiles = false)
    {
        var prompt = TransferPrompt("TO_TRANSFER_DAMAGE_FROM", transferAll);
        prompt.Add("isLocal", local);
        prompt.Add("allPiles", allPiles);
        return prompt;
    }

    public static LocString TransferBlockFromSelectionPrompt(bool transferAll = false) =>
        TransferPrompt("TO_TRANSFER_BLOCK_FROM", transferAll);

    public static LocString TransferSelectionPrompt(AbstractModel source, TransferKind transferKind,
        TransferSelectionKind kind = TransferSelectionKind.FromTo, decimal? transferAmount = null,
        bool transferAll = false)
    {
        bool from = kind == TransferSelectionKind.From;
        LocString prompt = transferKind switch
        {
            TransferKind.Damage => from
                ? TransferDamageFromSelectionPrompt(transferAll: transferAll)
                : TransferDamageSelectionPrompt(transferAll),
            TransferKind.Block => from
                ? TransferBlockFromSelectionPrompt(transferAll)
                : TransferBlockSelectionPrompt(transferAll),
            _ => throw new ArgumentOutOfRangeException(nameof(transferKind), transferKind,
                "Energy transfers use TransferEnergyPrompt")
        };

        if (source is CardModel)
        {
            prompt.Add(((CardModel)source).DynamicVars[TransferVar.Key]);
        }
        else if (source is DiscombobulatorPower)
        {
            prompt.Add(new TransferVar(((DiscombobulatorPower)source).Amount));
        }
        else if (source is DiscombobulatorSlottedRelic && transferAmount is { } amount)
        {
            prompt.Add(new TransferVar(amount));
        }

        return prompt;
    }
    
    public static LocString TransferEnergyPrompt(int amount, AbstractModel iconSource)
    {
        LocString prompt = new LocString("card_selection", "TO_TRANSFER_ENERGY");
        prompt.Add("EnergyTransfer", amount == 1 ? "" : $"[blue]{amount}[/blue] ");
        prompt.Add("energyPrefix", EnergyIconHelper.GetPrefix(iconSource));

        return prompt;
    }
    
    public static LocString RerollSelectionPrompt => new LocString("card_selection", "TO_REROLL");
    
    public static LocString RerollRemoveSelectionPrompt => new LocString("card_selection", "TO_REROLL_REMOVE");
    
    public static LocString RerollCurseStatusPrompt => new LocString("card_selection", "TO_REROLL_CURSE_STATUS");

    public static LocString RerollAsPrompt(CardType type = CardType.Attack, CardRarity rarity = CardRarity.Common,
        bool addOnly = false)
    {
        var sType = type switch
        {
            CardType.Attack => "Attack",
            CardType.Skill => "Skill",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        var sRarity = rarity switch
        {
            CardRarity.Common => "Common",
            CardRarity.Uncommon => "Uncommon",
            CardRarity.Rare => "Rare",
            _ => throw new ArgumentOutOfRangeException(nameof(rarity), rarity, null)
        };
        
        var aOrAn = rarity == CardRarity.Uncommon ? "an" : "a";

        var prompt = addOnly ? new LocString("card_selection", "TO_REROLL_ADD") 
            : new LocString("card_selection", "TO_REROLL_AS");
        prompt.Add("AorAn", aOrAn);
        prompt.Add("RerollAs", string.Join(" ", sRarity, sType));
        return prompt;
    }

    public static LocString ExhaustDiscardPrompt => new LocString("card_selection", "TO_EXHAUST");

    public static LocString CopySelectionPrompt => new LocString("card_selection", "TO_COPY");

    public static LocString RetainSelectionPrompt => new LocString("card_selection", "TO_RETAIN");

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