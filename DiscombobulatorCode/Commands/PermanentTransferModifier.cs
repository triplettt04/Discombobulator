using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Commands;

/// <summary>
/// A permanent change to a deck card's base damage and Block from a Transfer done outside combat (The Lopsided Scale).
/// Card var values aren't saved with the run, so this modifier saves the change and re-applies it to the card.
///
/// Applying is idempotent: <see cref="_appliedDamage"/>/<see cref="_appliedBlock"/> track what's already in the card's
/// vars. A clone copies both the vars and these fields, so it doesn't apply twice; a card loaded from a save starts
/// with fresh vars and nothing applied, so it gets the full change.
/// </summary>
public class PermanentTransferModifier : CardModifier
{
    public decimal Damage;
    public decimal Block;

    private decimal _appliedDamage;
    private decimal _appliedBlock;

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

        if (kind == TransferKind.Damage)
            modifier.Damage += amount;
        else if (kind == TransferKind.Block)
            modifier.Block += amount;
        else
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only Damage and Block can be changed permanently.");
        modifier.Sync(card);
    }

    public override void OnInitialApplication()
    {
        if (Owner != null)
            Sync(Owner);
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
            Sync(Owner);
    }

    /// <summary> Brings the card's vars in line with the saved change, applying only what isn't there yet. </summary>
    private void Sync(CardModel card)
    {
        _appliedDamage += Apply(card, TransferKind.Damage, Damage - _appliedDamage);
        _appliedBlock += Apply(card, TransferKind.Block, Block - _appliedBlock);
    }

    private static decimal Apply(CardModel card, TransferKind kind, decimal delta)
    {
        if (delta == 0 || TransferCmd.ReceivingVarName(card, kind) is not { } name)
            return 0;

        card.DynamicVars[name].BaseValue += delta;
        TransferCmd.SyncCalculated(card, kind);
        return delta;
    }
}