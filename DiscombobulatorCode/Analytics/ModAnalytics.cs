using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// What gameplay code calls to record a run counter. Each method owns the format of its tally keys, so call sites
/// stay one line and a key can't drift between two places. Keys are "prefix:item"; the queries in analytics/queries
/// read them by prefix, so renaming a prefix needs a <see cref="RunRow.Schema"/> bump.
/// To add a metric: add a prefix to <see cref="Keys"/>, a method here, a call at the gameplay site, and a query.
/// </summary>
public static class ModAnalytics
{
    /// <summary> Tally key prefixes, as they appear in the uploaded row and in the v_tally view. </summary>
    public static class Keys
    {
        public const string CardPlayed = "play:";
        public const string Fights = "fights";
        public const string Siphon = "siphon:";
        public const string SiphonSource = "siphon_src:";
        public const string SiphonsPerFight = "siphon_fight:";
        public const string RerollRandom = "reroll:random";
        public const string RerollChosen = "reroll:chosen";
        public const string RerollFrom = "reroll_from:";
        public const string RerollInto = "reroll_into:";
        public const string RerollsPerFight = "reroll_fight:";
        public const string Transfer = "transfer:";
        public const string TransferAmount = "transfer_amt:";
        public const string Slot = "slot:";
        public const string Unslot = "unslot:";
        public const string SlotVia = "slot_via:";
        public const string SlottedFloors = "slotted_floors:";
        public const string SlottedUpgrade = "slot_upgrade:";
        public const string RelicUpgrade = "relic_upgrade:";
        public const string Service = "service:";
        public const string ServiceGold = "service_gold:";
        public const string EventPick = "event_pick:";
        public const string PotionRerollFrom = "potion_reroll_from:";
        public const string PotionRerollInto = "potion_reroll_into:";

        /// <summary> Bookkeeping: the last floor counted by <see cref="FloorEntered"/>. Not uploaded. </summary>
        public const string LastFloor = "_last_floor";
    }

    // --- Combat: counted for the run and for the floor they happened on, so each fight's counters can be read apart ---

    public static void CardPlayed(Player player, CardModel card) => RunTally.AddOnFloor(player, Keys.CardPlayed, card);

    public static void Siphoned(Player player, ModelId relicId, AbstractModel? source)
    {
        RunTally.AddOnFloor(player, Keys.Siphon + RunTally.Label(relicId));
        RunTally.AddOnFloor(player, Keys.SiphonSource, source);
    }

    public static void Transferred(Player player, TransferKind kind, int amount)
    {
        var label = TransferLabel(kind);
        RunTally.AddOnFloor(player, Keys.Transfer + label);
        RunTally.AddOnFloor(player, Keys.TransferAmount + label, amount);
    }

    public static void Rerolled(Player player, AbstractModel original, AbstractModel result, bool wasRandom)
    {
        RunTally.AddOnFloor(player, wasRandom ? Keys.RerollRandom : Keys.RerollChosen);
        RunTally.AddOnFloor(player, Keys.RerollFrom, original);
        RunTally.AddOnFloor(player, Keys.RerollInto, result);
    }

    public static void PotionRerolled(Player player, PotionModel from, PotionModel into)
    {
        RunTally.AddOnFloor(player, Keys.PotionRerollFrom, from);
        RunTally.AddOnFloor(player, Keys.PotionRerollInto, into);
    }

    /// <summary> Counts one finished fight per player, with its exact Siphon and Reroll counts. Call before the combat history is cleared. </summary>
    public static void FightEnded(IEnumerable<Player> players)
    {
        foreach (var player in players)
        {
            RunTally.Add(player, Keys.Fights);
            // Every fight gets a count key, "0" included, so they add up to "fights"
            RunTally.Add(player, Keys.SiphonsPerFight + ModCombatHistory.Siphons(player).Count());
            RunTally.Add(player, Keys.RerollsPerFight + ModCombatHistory.Rerolls(player).Count());
        }
    }

    // --- Map ---

    /// <summary> Counts a floor of exposure for each slotted relic. Safe to call again on the same floor (on load). </summary>
    public static void FloorEntered(IRunState runState)
    {
        int floor = runState.TotalFloor;
        foreach (var player in runState.Players)
        {
            if (RunTally.Get(player, Keys.LastFloor) >= floor)
                continue;
            RunTally.Set(player, Keys.LastFloor, floor);
            foreach (var relicId in SlottedRelicCatalog.SlottedIds(player))
                RunTally.Add(player, Keys.SlottedFloors + RunTally.Label(relicId));
        }
    }

    // --- Slotted relics and upgrades ---

    public static void Slotted(Player player, RelicModel relic, ModelId? replaced, AbstractRoom? room)
    {
        if (replaced != null)
            RunTally.Add(player, Keys.Unslot + RunTally.Label(replaced));
        RunTally.Add(player, Keys.Slot, relic);
        RunTally.Add(player, Keys.SlotVia + RoomLabel(room));
    }

    public static void SlottedRelicUpgraded(Player player, ModelId relicId) =>
        RunTally.Add(player, Keys.SlottedUpgrade + RunTally.Label(relicId));

    public static void RelicUpgraded(RelicModel relic) => RunTally.Add(relic.Owner, Keys.RelicUpgrade, relic);

    // --- Merchant and events ---

    /// <param name="serviceKey">The service's stable <c>AnalyticsKey</c>, not its class name.</param>
    public static void ServiceUsed(Player player, string serviceKey, int gold)
    {
        RunTally.Add(player, Keys.Service + serviceKey);
        RunTally.Add(player, Keys.ServiceGold + serviceKey, gold);
    }

    /// <summary> A second-level pick inside an event: which option, and what it acted on or rolled. </summary>
    public static void EventPick(Player? player, ModelId eventId, string choice, string detail) =>
        RunTally.Add(player, $"{Keys.EventPick}{RunTally.Label(eventId)}:{choice}:{detail}");

    public static void EventPick(Player? player, ModelId eventId, string choice, ModelId? target) =>
        EventPick(player, eventId, choice, RunTally.Label(target));

    // --- Labels: fixed strings, so renaming an enum value doesn't split the data ---

    private static string TransferLabel(TransferKind kind) => kind switch
    {
        TransferKind.Damage => "damage",
        TransferKind.Block => "block",
        TransferKind.Energy => "energy",
        _ => "unknown",
    };

    // RoomType is the game's enum, so its names are the game's to keep stable
    private static string RoomLabel(AbstractRoom? room) => room?.RoomType.ToString().ToLowerInvariant() ?? "unknown";
}
