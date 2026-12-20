using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.History;

public class TransferredEntry(
    TransferKind kind,
    CardModel giver,
    IReadOnlyList<CardModel> receivers,
    decimal removed,
    decimal added,
    Player player,
    AbstractModel source,
    int roundNumber,
    CombatSide currentSide,
    CombatHistory history,
    IEnumerable<Player> players,
    IReadOnlyList<CardModel>? spreadReceivers = null,
    decimal spreadAdded = 0)
    : CombatHistoryEntry(player.Creature, roundNumber, currentSide, history, players)
{
    public TransferKind Kind { get; } = kind;

    public CardModel Giver { get; } = giver;

    /// <summary> Every card that received: the Transfer's own targets, then <see cref="SpreadReceivers"/>. </summary>
    public IReadOnlyList<CardModel> Receivers { get; } = [..receivers, ..spreadReceivers ?? []];

    /// <summary> The cards Distribution also gave to, each getting <see cref="SpreadAdded"/>. </summary>
    public IReadOnlyList<CardModel> SpreadReceivers { get; } = spreadReceivers ?? [];

    public decimal Removed { get; } = removed;

    /// <summary> What each of the Transfer's own targets got. </summary>
    public decimal Added { get; } = added;

    /// <summary> What each of <see cref="SpreadReceivers"/> got (Distribution's capped share, with bonuses). </summary>
    public decimal SpreadAdded { get; } = spreadAdded;

    public decimal AddedTo(CardModel card) => SpreadReceivers.Contains(card) ? SpreadAdded : Added;

    public decimal TotalAdded => Receivers.Sum(AddedTo);

    public Player Player { get; } = player;

    public AbstractModel Source { get; } = source;

    public override string Description =>
        $"{Player.Character.Id.Entry} transferred {TotalAdded} {Kind} from {Giver.Id.Entry} to {Receivers.Count} card(s) (from {Source.Id.Entry})";
}
