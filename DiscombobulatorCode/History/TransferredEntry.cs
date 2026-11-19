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
    IEnumerable<Player> players)
    : CombatHistoryEntry(player.Creature, roundNumber, currentSide, history, players)
{
    public TransferKind Kind { get; } = kind;

    public CardModel Giver { get; } = giver;

    public IReadOnlyList<CardModel> Receivers { get; } = receivers;

    public decimal Removed { get; } = removed;

    public decimal Added { get; } = added;

    public Player Player { get; } = player;

    public AbstractModel Source { get; } = source;

    public override string Description =>
        $"{Player.Character.Id.Entry} transferred {Added} {Kind} from {Giver.Id.Entry} to {Receivers.Count} card(s) (from {Source.Id.Entry})";
}
