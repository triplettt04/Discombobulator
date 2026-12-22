using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Commands;

/// <summary>
/// Records changes made directly to a card's base damage and Block, so they survive a downgrade
/// (<see cref="CardModel.DowngradeInternal"/> replaces the card's vars with fresh ones).
///
/// The changes live in the card's vars; this only re-applies them after a reset. A clone copies both the vars and this
/// record, so nothing is applied twice.
/// </summary>
public abstract class BaseValueModifier : CardModifier
{
    public decimal Damage;
    public decimal Block;

    // What a downgraded card was too low to lose. Taken when an upgrade raises the value again, so that a Strike+ that
    // gave away all 9 damage stays at 0 through both the downgrade (base 6) and the re-upgrade.
    private decimal _owedDamage;
    private decimal _owedBlock;

    // The vars the changes were applied to. A downgrade to a level above 0 replays upgrades on fresh vars before
    // OnDowngrade runs; those upgrades must not collect what's owed.
    private DynamicVarSet? _appliedTo;

    /// <summary> Changes the card's base value now, and records the change. </summary>
    protected void Change(CardModel card, TransferKind kind, decimal delta)
    {
        if (delta == 0 || TransferCmd.ReceivingVarName(card, kind) is not { } name)
            return;

        card.DynamicVars[name].BaseValue += delta;
        TransferCmd.SyncCalculated(card, kind);
        _appliedTo = card.DynamicVars;

        if (kind == TransferKind.Damage)
            Damage += delta;
        else if (kind == TransferKind.Block)
            Block += delta;
        else
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only Damage and Block have a base value.");
    }

    /// <summary> Applies the whole record to a card whose vars were just created or reset. </summary>
    protected void ApplyToFreshVars(CardModel card)
    {
        _owedDamage = Apply(card, TransferKind.Damage, Damage);
        _owedBlock = Apply(card, TransferKind.Block, Block);
        _appliedTo = card.DynamicVars;
    }

    public override void OnDowngrade()
    {
        base.OnDowngrade();
        if (Owner != null)
            ApplyToFreshVars(Owner);
    }

    public override void OnUpgrade()
    {
        if (Owner is not { } card || !ReferenceEquals(_appliedTo, card.DynamicVars) || (_owedDamage == 0 && _owedBlock == 0))
            return;

        _owedDamage = Apply(card, TransferKind.Damage, -_owedDamage);
        _owedBlock = Apply(card, TransferKind.Block, -_owedBlock);
        TransferCmd.RefreshOnTable([card]);
    }

    public override void AfterClonedOnCard(CardModel card) => _appliedTo = card.DynamicVars;

    /// <summary> Changes the base value without reducing it below 0, and returns the part that couldn't be taken. </summary>
    private static decimal Apply(CardModel card, TransferKind kind, decimal delta)
    {
        if (delta == 0 || TransferCmd.ReceivingVarName(card, kind) is not { } name)
            return 0;

        var value = card.DynamicVars[name];
        var applied = Math.Max(delta, -Math.Max(0, value.BaseValue));
        value.BaseValue += applied;
        TransferCmd.SyncCalculated(card, kind);
        return applied - delta;
    }
}
