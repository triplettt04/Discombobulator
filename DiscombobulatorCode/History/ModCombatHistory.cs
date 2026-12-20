using Discombobulator.DiscombobulatorCode.Analytics;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.History;

public static class ModCombatHistory
{
    private static CombatHistory History => CombatManager.Instance.History;

    /// <param name="pick">How the relic was picked, for analytics (see <see cref="ModAnalytics.SiphonPick"/>).</param>
    public static SiphonedEntry? Siphoned(DiscombobulatorSlottedRelic slottedRelic, Player player, AbstractModel? source,
        string pick = ModAnalytics.SiphonPick.Direct)
    {
        if (player.Creature.CombatState is not { } state)
            return null;

        var entry = new SiphonedEntry(slottedRelic, player, source,
            state.RoundNumber, state.CurrentSide, History, state.Players);
        History.Add(state, entry);
        ModAnalytics.Siphoned(player, slottedRelic.RelicId, source, pick);
        return entry;
    }

    public static TransferredEntry? Transferred(
        TransferKind kind,
        CardModel giver,
        IReadOnlyList<CardModel> receivers,
        decimal removed,
        decimal added,
        Player player,
        AbstractModel source,
        IReadOnlyList<CardModel>? spreadReceivers = null,
        decimal spreadAdded = 0)
    {
        if (player.Creature.CombatState is not { } state)
            return null;

        var entry = new TransferredEntry(kind, giver, receivers, removed, added, player, source,
            state.RoundNumber, state.CurrentSide, History, state.Players, spreadReceivers, spreadAdded);
        History.Add(state, entry);
        ModAnalytics.Transferred(player, kind, entry.AddedTo, giver, entry.Receivers, source);
        return entry;
    }

    public static RerolledEntry? Rerolled(
        CardModel original,
        CardModel result,
        bool wasRandom,
        Player player,
        AbstractModel source,
        bool forced = false)
    {
        if (player.Creature.CombatState is not { } state)
            return null;

        var entry = new RerolledEntry(original, result, wasRandom, player, source,
            state.RoundNumber, state.CurrentSide, History, state.Players);
        History.Add(state, entry);
        ModAnalytics.Rerolled(player, original, result, wasRandom, source, forced);
        return entry;
    }

    public static IEnumerable<SiphonedEntry> Siphons(Player? player = null) =>
        History.Entries.OfType<SiphonedEntry>().Where(e => player == null || e.Player == player);

    public static IEnumerable<TransferredEntry> Transfers(Player? player = null, TransferKind? kind = null) =>
        History.Entries.OfType<TransferredEntry>()
            .Where(e => (player == null || e.Player == player) && (kind == null || e.Kind == kind));

    public static IEnumerable<RerolledEntry> Rerolls(Player? player = null) =>
        History.Entries.OfType<RerolledEntry>().Where(e => player == null || e.Player == player);
}