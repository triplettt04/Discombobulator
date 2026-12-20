using Discombobulator.DiscombobulatorCode.Patches;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Discombobulator.DiscombobulatorCode.Commands;

public enum TransferSelectionKind
{
    /// <summary> Two cards: transfer from the first to the second. </summary>
    FromTo,

    /// <summary> One card to transfer from (it gives to every other card). </summary>
    From,

    /// <summary> One card to transfer to (the giver is already known). </summary>
    To
}

public sealed class TransferSelection(
    TransferSelectionKind kind,
    CardModel? giver,
    decimal amount,
    TransferKind transferKind,
    Player player,
    AbstractModel source,
    bool transferAll = false)
{
    public static TransferSelection? Current { get; private set; }
    public TransferSelectionKind Kind { get; } = kind;

    public CardModel? Giver { get; } = giver;

    public decimal Amount { get; } = amount;
    public TransferKind TransferKind { get; } = transferKind;
    public Player Player { get; } = player;
    public AbstractModel Source { get; } = source;
    public bool TransferAll { get; } = transferAll;

    public NPlayerHand.Mode HandMode =>
        Kind == TransferSelectionKind.FromTo ? NPlayerHand.Mode.UpgradeSelect : NPlayerHand.Mode.SimpleSelect;

    public IDisposable Begin()
    {
        var previous = Current;
        Current = this;
        return new Scope(previous);
    }

    /// <summary> Applies the transfer to a preview copy of the selected card, when only one card is picked. </summary>
    public void ApplySinglePreview(CardModel preview)
    {
        if (Kind == TransferSelectionKind.From)
            ApplyGiverPreview(preview);
        else
            ApplyReceiverPreview(preview, Giver);
    }

    public void ApplyGiverPreview(CardModel preview)
    {
        if (TransferCmd.ComputeTransfer(preview, Amount, TransferKind, Player, Source, TransferAll) is not { } transfer)
            return;

        var value = preview.DynamicVars[transfer.VarName];
        var after = Math.Max(value.BaseValue - transfer.Removed, 0);
        if (after == value.BaseValue)
            return;

        value.BaseValue = after;
        TransferCmd.SyncCalculated(preview, TransferKind);
        if (TransferCmd.DisplayVar(preview, TransferKind) is { } shown)
            TransferPreviewHighlight.MarkDecreased(shown);
    }
    
    public void ApplyReceiverPreview(CardModel preview, CardModel? giver)
    {
        var varName = TransferCmd.ReceivingVarName(preview, TransferKind);
        if (varName == null)
            return;

        decimal added = giver != null
            ? TransferCmd.ComputeTransfer(giver, Amount, TransferKind, Player, Source, TransferAll)?.Added ?? 0
            : TransferAll ? 0 // Unknown until the giver is chosen
            : Amount + TransferCmd.TransferBonus(Player, TransferKind);
        if (added == 0)
            return;

        // UpgradeValueBy also flags the value as changed, so it shows green like an upgrade.
        preview.DynamicVars[varName].UpgradeValueBy(added);
        TransferCmd.SyncCalculated(preview, TransferKind, highlight: true);
    }

    /// <summary>
    /// What Distribution would give each other eligible card in Hand, given the cards picked so far; null when nothing.
    /// It needs a known giver: <see cref="Giver"/>, or the first card picked for a from/to Transfer. A "From" pick
    /// gives the full amount to every other card, so there is nothing extra to show.
    /// </summary>
    public decimal? SpreadAdded(IReadOnlyList<CardModel> selected)
    {
        if (Kind == TransferSelectionKind.From || TransferKind == TransferKind.Energy)
            return null;
        var distribution = TransferCmd.DistributionAmount(Player);
        if (distribution <= 0)
            return null;

        var giver = Kind == TransferSelectionKind.FromTo ? selected.FirstOrDefault() : Giver;
        if (giver == null || TransferCmd.ComputeTransfer(giver, Amount, TransferKind, Player, Source, TransferAll) is not { } transfer)
            return null;

        var added = TransferCmd.DistributionAdded(transfer, distribution);
        return added == 0 ? null : added;
    }

    /// <summary> The giver the spread comes from, which never gets a share of it. </summary>
    public CardModel? SpreadGiver(IReadOnlyList<CardModel> selected) =>
        Kind == TransferSelectionKind.FromTo ? selected.FirstOrDefault() : Giver;

    /// <summary> Applies Distribution's share to a preview copy of a card left in Hand. </summary>
    public void ApplySpreadPreview(CardModel preview, decimal added)
    {
        if (!TransferCmd.CanTransfer(preview, TransferKind) || TransferCmd.ReceivingVarName(preview, TransferKind) is not { } varName)
            return;

        preview.DynamicVars[varName].UpgradeValueBy(added);
        TransferCmd.SyncCalculated(preview, TransferKind, highlight: true);
    }

    private sealed class Scope(TransferSelection? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Current = previous;
        }
    }
}