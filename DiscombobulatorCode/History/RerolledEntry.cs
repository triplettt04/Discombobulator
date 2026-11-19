using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.History;

public class RerolledEntry(
    CardModel original,
    CardModel result,
    bool wasRandom,
    Player player,
    AbstractModel source,
    int roundNumber,
    CombatSide currentSide,
    CombatHistory history,
    IEnumerable<Player> players)
    : CombatHistoryEntry(player.Creature, roundNumber, currentSide, history, players)
{
    public CardModel Original { get; } = original;
    public CardModel Result { get; } = result;

    public bool WasRandom { get; } = wasRandom;

    public Player Player { get; } = player;

    public AbstractModel Source { get; } = source;

    public override string Description =>
        $"{Player.Character.Id.Entry} rerolled {Original.Id.Entry} into {Result.Id.Entry}";
}
