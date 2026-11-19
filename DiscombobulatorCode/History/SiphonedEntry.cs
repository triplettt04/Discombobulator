using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.History;

public class SiphonedEntry(
    DiscombobulatorSlottedRelic slottedRelic,
    Player player,
    AbstractModel? source,
    int roundNumber,
    CombatSide currentSide,
    CombatHistory history,
    IEnumerable<Player> players)
    : CombatHistoryEntry(player.Creature, roundNumber, currentSide, history, players)
{
    public DiscombobulatorSlottedRelic SlottedRelic { get; } = slottedRelic;

    public Player Player { get; } = player;

    public AbstractModel? Source { get; } = source;
    
    public int? CooldownApplied { get; internal set; }

    public override string Description =>
        $"{Player.Character.Id.Entry} siphoned {SlottedRelic.Id.Entry}" +
        (Source != null ? $" (from {Source.Id.Entry})" : "");
}