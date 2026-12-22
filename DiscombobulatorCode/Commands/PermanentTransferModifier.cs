using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Commands;

/// <summary>
/// A permanent change to a deck card's base damage and Block from a Transfer done outside combat (The Lopsided Scale).
/// Card var values aren't saved with the run, so this modifier saves the change and re-applies it to the card.
///
/// A card loaded from a save starts with fresh vars, so it gets the full change.
/// </summary>
public class PermanentTransferModifier : BaseValueModifier
{
    private const string SaveDamage = "TransferDamage";
    private const string SaveBlock = "TransferBlock";

    public static void Add(CardModel card, TransferKind kind, decimal amount)
    {
        var modifier = card.GetModifier<PermanentTransferModifier>();
        if (modifier == null)
        {
            CardModifier.AddModifier<PermanentTransferModifier>(card);
            modifier = card.GetModifier<PermanentTransferModifier>();
            if (modifier == null)
                return;
        }

        modifier.Change(card, kind, amount);
    }

    public override void StoreSaveData(ModifierSave save)
    {
        save.IntProperties ??= [];
        save.IntProperties[SaveDamage] = (int)Damage;
        save.IntProperties[SaveBlock] = (int)Block;
    }

    public override void LoadSaveData(ModifierSave save)
    {
        if (save.IntProperties is { } props)
        {
            Damage = props.GetValueOrDefault(SaveDamage);
            Block = props.GetValueOrDefault(SaveBlock);
        }

        if (Owner != null)
            ApplyToFreshVars(Owner);
    }
}
