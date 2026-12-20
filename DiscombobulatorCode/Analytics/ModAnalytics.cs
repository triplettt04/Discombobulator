using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
        /// <summary> Siphons lost because no slotted relic was ready, per source (labelled as for <see cref="SiphonSource"/>). </summary>
        public const string SiphonFizzled = "siphon_fizzle:";
        /// <summary> How each Siphoned relic was picked: one of <see cref="SiphonPick"/>. </summary>
        public const string SiphonPicked = "siphon_pick:";
        /// <summary> Extra times a Siphon fired its relic's effect, per source: "doubled" (Rusted Workbench) or the power or relic adding them. </summary>
        public const string SiphonExtra = "siphon_extra:";
        /// <summary> Extra times a Siphon fired, per slotted relic. </summary>
        public const string SiphonExtraRelic = "siphon_extra_relic:";
        public const string RerollRandom = "reroll:random";
        public const string RerollChosen = "reroll:chosen";
        public const string RerollFrom = "reroll_from:";
        public const string RerollInto = "reroll_into:";
        public const string RerollForced = "reroll:forced";
        public const string RerollOffered = "reroll_offer:";
        public const string RerollPicked = "reroll_pick:";
        public const string RerollsPerFight = "reroll_fight:";
        /// <summary> Rerolls, per source: the card, power, relic or potion that made them. </summary>
        public const string RerollSource = "reroll_src:";
        /// <summary> Chosen Rerolls that showed exactly n options. </summary>
        public const string RerollOptions = "reroll_options:";
        /// <summary> Chosen Rerolls whose option count a power, relic or enchantment changed, per source (Loaded Dice, Trick Card, Gardening Gloves). </summary>
        public const string RerollOptionSource = "reroll_opt_src:";
        /// <summary> Chosen Rerolls where the player picked none of the options, per card that kept its place. </summary>
        public const string RerollSkipped = "reroll_skip:";
        /// <summary> Rerolls this player caused on another player's card, per source. Counted for the player who caused them. </summary>
        public const string RerollAlly = "reroll_ally:";
        public const string Transfer = "transfer:";
        public const string TransferAmount = "transfer_amt:";
        /// <summary> Transfers, per "kind:SOURCE": the card, power or relic that made them. </summary>
        public const string TransferSource = "transfer_src:";
        /// <summary> Amount moved (every receiver's share), per "kind:SOURCE". </summary>
        public const string TransferSourceAmount = "transfer_src_amt:";
        /// <summary> Times a card gave its value, per "kind:CARD". </summary>
        public const string TransferGiver = "transfer_give:";
        /// <summary> Times a card received a Transfer, per "kind:CARD". </summary>
        public const string TransferReceiver = "transfer_recv:";
        /// <summary> Transfers that reached exactly n cards (n capped at <see cref="MaxFanOut"/>). </summary>
        public const string TransferFanOut = "transfer_fanout:";
        /// <summary> Bonus amount added to Transfers (every receiver's share), per "kind:SOURCE" (Overcharge, Counterweight). </summary>
        public const string TransferBonus = "transfer_bonus:";
        /// <summary> Cards of another player that received a Transfer, per "kind:SOURCE". </summary>
        public const string TransferAlly = "transfer_ally:";
        /// <summary> Amount another player's cards received, per "kind:SOURCE". </summary>
        public const string TransferAllyAmount = "transfer_ally_amt:";
        public const string Cooldown = "cooldown:";
        public const string CooldownAmount = "cooldown_amt:";
        public const string CooldownRelic = "cooldown_relic:";
        public const string CooldownSource = "cooldown_src:";
        /// <summary> Cooldown reductions that found no slotted relic to reduce, per source. </summary>
        public const string CooldownFizzled = "cooldown_fizzle:";
        public const string Slot = "slot:";
        public const string SlotOffered = "slot_offer:";
        public const string SlotScreen = "slot_screen:";
        public const string SlotEmpty = "slot_empty:";
        public const string SlotOutcome = "slot_outcome:";
        public const string SlotHeld = "slot_held:";
        public const string SlotKept = "slot_kept:";
        public const string Unslot = "unslot:";
        public const string SlotVia = "slot_via:";
        public const string SlottedFloors = "slotted_floors:";
        public const string SlottedFights = "slotted_fights:";
        public const string SlottedUpgrade = "slot_upgrade:";
        public const string RelicUpgrade = "relic_upgrade:";
        /// <summary> Relic upgrades, per source: "merchant", or the relic or event that gave them. </summary>
        public const string RelicUpgradeSource = "relic_upgrade_src:";
        /// <summary> Slotted relic upgrades, per source, as for <see cref="RelicUpgradeSource"/>. </summary>
        public const string SlottedUpgradeSource = "slot_upgrade_src:";
        public const string Service = "service:";
        public const string ServiceGold = "service_gold:";
        public const string EventPick = "event_pick:";
        public const string PotionRerollFrom = "potion_reroll_from:";
        public const string PotionRerollInto = "potion_reroll_into:";
        /// <summary> Potion Rerolls, per source. </summary>
        public const string PotionRerollSource = "potion_reroll_src:";
        /// <summary> Each potion a chosen potion Reroll offered. </summary>
        public const string PotionRerollOffered = "potion_reroll_offer:";
        /// <summary> The potion picked from a chosen potion Reroll. </summary>
        public const string PotionRerollPicked = "potion_reroll_pick:";
        public const string MycologistOffered = "myco_offer:";

        // Herb and Mushroom: each key starts with the power's AnalyticsKey ("herb" or "mushroom"), e.g. "mushroom_apply:enemy".
        // Targets are "self", "ally" or "enemy", seen from the player credited (whoever applied the Herb or Mushroom).
        /// <summary> Times stacks were applied to a target. </summary>
        public const string RollingApplied = "_apply:";
        /// <summary> Stacks applied to a target. </summary>
        public const string RollingAppliedAmount = "_apply_amt:";
        /// <summary> Times stacks were applied, per "target:SOURCE": the card, relic, power, potion or enchantment (see <see cref="SourceLabel"/>). </summary>
        public const string RollingAppliedSource = "_apply_src:";
        /// <summary> Stacks applied, per "target:SOURCE". </summary>
        public const string RollingAppliedSourceAmount = "_apply_src_amt:";
        /// <summary> Effects rolled, per "target:POWER". </summary>
        public const string RollingEffect = "_effect:";
        /// <summary> The amount of each effect rolled (its absolute value, before Artifact or other modifiers), per "target:POWER". </summary>
        public const string RollingEffectAmount = "_effect_amt:";
        /// <summary> Stacks triggered (each one rolls an effect), per source: "turn_start", or the card or potion that triggered them. </summary>
        public const string RollingTrigger = "_trigger:";
        /// <summary> Turn starts on which exactly n stacks triggered, n ≥ 1. </summary>
        public const string RollingTurn = "_turn:";
        /// <summary> Stacks triggered at the start of turn t of a fight (t capped at <see cref="MaxTurnNumber"/>). </summary>
        public const string RollingTurnNumber = "_turn_no:";

        /// <summary> Bookkeeping: the last floor counted by <see cref="FloorEntered"/>. Not uploaded. </summary>
        public const string LastFloor = "_last_floor";
    }

    // --- Combat: counted for the run and for the floor they happened on, so each fight's counters can be read apart ---

    public static void CardPlayed(Player player, CardModel card) => RunTally.AddOnFloor(player, Keys.CardPlayed, card);

    /// <summary> How a Siphoned relic was picked. </summary>
    public static class SiphonPick
    {
        /// <summary> The player picked it from several ready relics. </summary>
        public const string Chosen = "chosen";
        /// <summary> A random Siphon picked it. </summary>
        public const string Random = "random";
        /// <summary> The only ready relic, picked without asking. </summary>
        public const string Auto = "auto";
        /// <summary> Siphon ALL. </summary>
        public const string All = "all";
        /// <summary> An effect Siphoned a set relic (Tool Belt's leftmost). </summary>
        public const string Direct = "direct";
    }

    public static void Siphoned(Player player, ModelId relicId, AbstractModel? source, string pick)
    {
        RunTally.AddOnFloor(player, Keys.Siphon + RunTally.Label(relicId));
        RunTally.AddOnFloor(player, Keys.SiphonSource, source);
        RunTally.AddOnFloor(player, Keys.SiphonPicked + pick);
    }

    /// <summary> Transfers that reached more cards than this are counted as this many. </summary>
    public const int MaxFanOut = 10;

    public static void Transferred(Player player, TransferKind kind, Func<CardModel, decimal> addedTo, CardModel giver,
        IReadOnlyList<CardModel> receivers, AbstractModel? source)
    {
        var label = TransferLabel(kind);
        // The total added across every receiver, truncated like the game's own totals
        int amount = (int)receivers.Sum(addedTo);
        RunTally.AddOnFloor(player, Keys.Transfer + label);
        RunTally.AddOnFloor(player, Keys.TransferAmount + label, amount);
        var src = $"{label}:{SourceLabel(source)}";
        RunTally.AddOnFloor(player, Keys.TransferSource + src);
        RunTally.AddOnFloor(player, Keys.TransferSourceAmount + src, amount);
        RunTally.AddOnFloor(player, $"{Keys.TransferGiver}{label}:{RunTally.Label(giver)}");
        foreach (var receiver in receivers)
            RunTally.AddOnFloor(player, $"{Keys.TransferReceiver}{label}:{RunTally.Label(receiver)}");
        RunTally.AddOnFloor(player, Keys.TransferFanOut + Math.Min(receivers.Count, MaxFanOut));

        var allyReceivers = receivers.Where(r => r.Owner != null && r.Owner != player).ToList();
        int allies = allyReceivers.Count;
        if (allies > 0)
        {
            RunTally.AddOnFloor(player, Keys.TransferAlly + src, allies);
            RunTally.AddOnFloor(player, Keys.TransferAllyAmount + src, (int)allyReceivers.Sum(addedTo));
        }
    }

    /// <param name="amount">What <paramref name="source"/> added, across every receiver.</param>
    public static void TransferBonus(Player player, TransferKind kind, AbstractModel source, decimal amount) =>
        RunTally.AddOnFloor(player, $"{Keys.TransferBonus}{TransferLabel(kind)}:{SourceLabel(source)}", (int)amount);

    /// <param name="forced">An effect turned the card into a set card (Darkstone Periapt), rather than the player Rerolling it.</param>
    public static void Rerolled(Player player, AbstractModel original, AbstractModel result, bool wasRandom,
        AbstractModel? source, bool forced = false)
    {
        RunTally.AddOnFloor(player, forced ? Keys.RerollForced : wasRandom ? Keys.RerollRandom : Keys.RerollChosen);
        RunTally.AddOnFloor(player, Keys.RerollFrom, original);
        RunTally.AddOnFloor(player, Keys.RerollInto, result);
        RunTally.AddOnFloor(player, Keys.RerollSource + SourceLabel(source));
        // Get You Hooked: the Reroll is the card owner's, but the player who caused it is credited here too
        if (SourceOwner(source) is { } causer && causer != player)
            RunTally.AddOnFloor(causer, Keys.RerollAlly + SourceLabel(source));
    }

    /// <summary>
    /// The cards a chosen Reroll of <paramref name="card"/> showed, and the one picked (null when the player picked
    /// none), with what changed how many options it showed.
    /// </summary>
    public static void RerollOptionsShown(Player player, CardModel card, IReadOnlyCollection<CardModel> options, CardModel? picked,
        IEnumerable<AbstractModel> optionSources)
    {
        foreach (var option in options)
            RunTally.AddOnFloor(player, Keys.RerollOffered, option);
        RunTally.AddOnFloor(player, Keys.RerollOptions + options.Count);
        foreach (var source in optionSources)
            RunTally.AddOnFloor(player, Keys.RerollOptionSource + SourceLabel(source));
        if (picked != null)
            RunTally.AddOnFloor(player, Keys.RerollPicked, picked);
        else
            RunTally.AddOnFloor(player, Keys.RerollSkipped, card);
    }

    /// <summary> The player a card, power, relic or potion belongs to. </summary>
    private static Player? SourceOwner(AbstractModel? source) => source switch
    {
        CardModel c => c.Owner,
        RelicModel r => r.Owner,
        PotionModel p => p.Owner,
        PowerModel p => p.Owner?.Player ?? p.Owner?.PetOwner,
        _ => null,
    };

    /// <summary> A slotted relic's cooldown changed. <paramref name="change"/> is what was actually applied: negative is a reduction. </summary>
    public static void CooldownChanged(Player? player, ModelId relicId, CooldownType type, int change, AbstractModel? source) =>
        RecordCooldown(player, relicId, CooldownLabel(type), change, source, countAmount: true);

    /// <summary>
    /// A power or relic changed the cooldown a Siphon resets to (Grease Can, Relic Circle), as item "cut_siphon" or
    /// "raise_siphon". <paramref name="change"/> is that modifier's own step, against the relic's max cooldown. A relic
    /// with an infinite cooldown counts the change but not its amount, which would only be the stand-in max.
    /// </summary>
    public static void SiphonCooldownModified(Player? player, ModelId relicId, AbstractModel source, int change, bool infiniteCooldown) =>
        RecordCooldown(player, relicId, "siphon", change, source, countAmount: !infiniteCooldown);

    private static void RecordCooldown(Player? player, ModelId relicId, string which, int change, AbstractModel? source, bool countAmount)
    {
        if (change == 0)
            return;
        var label = $"{(change < 0 ? "cut" : "raise")}_{which}";
        RunTally.AddOnFloor(player, Keys.Cooldown + label);
        if (countAmount)
            RunTally.AddOnFloor(player, Keys.CooldownAmount + label, Math.Abs(change));
        RunTally.AddOnFloor(player, $"{Keys.CooldownRelic}{label}:{RunTally.Label(relicId)}");
        // The card, power or relic behind it: one count per relic it changed
        RunTally.AddOnFloor(player, $"{Keys.CooldownSource}{label}:{RunTally.Label(source)}");
    }

    /// <summary> A Cooldown reduction found no slotted relic it could reduce. </summary>
    public static void CooldownFizzled(Player player, AbstractModel? source) =>
        RunTally.AddOnFloor(player, Keys.CooldownFizzled, source);

    /// <summary> <paramref name="lost"/> Siphons found no ready slotted relic, so did nothing. </summary>
    public static void SiphonFizzled(Player player, AbstractModel? source, int lost) =>
        RunTally.AddOnFloor(player, Keys.SiphonFizzled, source, lost);

    /// <summary> A Siphon fired its relic's effect <paramref name="extra"/> more times because of <paramref name="sourceLabel"/>. </summary>
    public static void SiphonExtraTriggers(Player? player, ModelId relicId, string sourceLabel, int extra)
    {
        if (extra <= 0)
            return;
        RunTally.AddOnFloor(player, Keys.SiphonExtra + sourceLabel, extra);
        RunTally.AddOnFloor(player, Keys.SiphonExtraRelic + RunTally.Label(relicId), extra);
    }

    public static void PotionRerolled(Player player, PotionModel from, PotionModel into, AbstractModel? source)
    {
        RunTally.AddOnFloor(player, Keys.PotionRerollFrom, from);
        RunTally.AddOnFloor(player, Keys.PotionRerollInto, into);
        RunTally.AddOnFloor(player, Keys.PotionRerollSource + SourceLabel(source));
    }

    /// <summary> The potions a chosen potion Reroll offered, and the one picked (null when the player picked none). </summary>
    public static void PotionRerollOptionsShown(Player player, IEnumerable<PotionModel> options, PotionModel? picked)
    {
        foreach (var option in options)
            RunTally.AddOnFloor(player, Keys.PotionRerollOffered, option);
        if (picked != null)
            RunTally.AddOnFloor(player, Keys.PotionRerollPicked, picked);
    }

    /// <summary> Counts one finished fight per player, with its exact Siphon and Reroll counts. Call before the combat history is cleared. </summary>
    public static void FightEnded(IEnumerable<Player> players)
    {
        foreach (var player in players)
        {
            // A fight that ended during turn start still counts that turn start
            TurnStartEnded(player);
            RunTally.Add(player, Keys.Fights);
            // Every fight gets a count key, "0" included, so they add up to "fights"
            RunTally.Add(player, Keys.SiphonsPerFight + ModCombatHistory.Siphons(player).Count());
            RunTally.Add(player, Keys.RerollsPerFight + ModCombatHistory.Rerolls(player).Count());
            // Each slotted relic's fights, so Siphons can be read per fight it could have been Siphoned in
            foreach (var relicId in SlottedRelicCatalog.SlottedIds(player))
                RunTally.Add(player, Keys.SlottedFights + RunTally.Label(relicId));
        }
    }

    // --- Herb and Mushroom ---

    /// <summary> Turn numbers above this are counted as this one, so the key count stays bounded. </summary>
    public const int MaxTurnNumber = 10;

    // What is applying Herb or Mushroom right now (RollingEffectPower.Give sets it). AsyncLocal, so it follows the apply
    // through its awaits into the AfterPowerAmountChanged hook, and two players' applications can't see each other's
    private static readonly AsyncLocal<AbstractModel?> ApplySource = new();

    /// <summary> Marks <paramref name="source"/> as what is applying Herb or Mushroom until disposed. </summary>
    public static IDisposable ApplyingFrom(AbstractModel? source)
    {
        var previous = ApplySource.Value;
        ApplySource.Value = source;
        return new RestoreSource(previous);
    }

    private sealed class RestoreSource(AbstractModel? previous) : IDisposable
    {
        public void Dispose() => ApplySource.Value = previous;
    }

    /// <summary>
    /// Stacks of Herb or Mushroom applied, credited to <paramref name="player"/>. The source is what
    /// <see cref="ApplyingFrom"/> marked; else <paramref name="fallback"/> (the card, or the model whose hook is running).
    /// </summary>
    public static void RollingApplied(Player player, string powerKey, Creature target, int amount, AbstractModel? fallback)
    {
        var label = TargetLabel(player, target);
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingApplied}{label}");
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingAppliedAmount}{label}", amount);
        var source = $"{label}:{SourceLabel(ApplySource.Value ?? fallback)}";
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingAppliedSource}{source}");
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingAppliedSourceAmount}{source}", amount);
    }

    /// <summary>
    /// A source's id. A slotted relic is its relic's id plus ":slotted", so it joins with the relic's name and stays
    /// apart from the relic held.
    /// </summary>
    public static string SourceLabel(AbstractModel? source) => source is DiscombobulatorSlottedRelic slotted
        ? $"{RunTally.Label(slotted.RelicId)}:slotted"
        : RunTally.Label(source);

    /// <summary> One effect a Herb or Mushroom rolled and applied. </summary>
    public static void RollingEffectApplied(Player player, string powerKey, ModelId effectId, Creature target, decimal amount)
    {
        var item = $"{TargetLabel(player, target)}:{RunTally.Label(effectId)}";
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingEffect}{item}");
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingEffectAmount}{item}", (int)Math.Abs(amount));
    }

    /// <summary> Stacks triggered by a card or potion (not turn start). </summary>
    public static void RollingTriggered(Player? player, string powerKey, AbstractModel? source, int stacks) =>
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingTrigger}{SourceLabel(source)}", stacks);

    // Turn-start triggers of every Herb and Mushroom the player has are added up here, and counted as one turn start
    // once the player's turn-start hooks are done (TurnStartEnded)
    private static readonly Dictionary<(Player Player, string PowerKey), int> TurnStartStacks = new();

    public static void RollingTriggeredAtTurnStart(Player player, string powerKey, int stacks)
    {
        if (stacks <= 0)
            return;
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingTrigger}turn_start", stacks);
        TurnStartStacks[(player, powerKey)] = TurnStartStacks.GetValueOrDefault((player, powerKey)) + stacks;
        int turn = Math.Min(player.PlayerCombatState?.TurnNumber ?? 1, MaxTurnNumber);
        RunTally.AddOnFloor(player, $"{powerKey}{Keys.RollingTurnNumber}{turn}", stacks);
    }

    /// <summary> The player's turn-start hooks are done: counts this turn start's Herb and Mushroom triggers. </summary>
    public static void TurnStartEnded(Player player)
    {
        foreach (var key in TurnStartStacks.Keys.Where(k => k.Player == player).ToList())
        {
            RunTally.AddOnFloor(player, $"{key.PowerKey}{Keys.RollingTurn}{TurnStartStacks[key]}");
            TurnStartStacks.Remove(key);
        }
    }

    private static string TargetLabel(Player player, Creature target) =>
        target.IsEnemy ? "enemy" : target == player.Creature ? "self" : "ally";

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

    /// <summary>
    /// Call once per screen, with what it showed before anything was slotted: the relics it offered, the relics already
    /// slotted, how many slots were empty, and the outcome: whether a relic was slotted and, if so, which slotted relic
    /// it replaced.
    /// </summary>
    public static void SlotScreenShown(Player player, IEnumerable<RelicModel> offered, IReadOnlyList<ModelId> slottedBefore,
        int emptySlots, bool slotted, ModelId? replaced, AbstractRoom? room)
    {
        RunTally.Add(player, Keys.SlotScreen + RoomLabel(room));
        RunTally.Add(player, Keys.SlotEmpty + emptySlots);
        RunTally.Add(player, Keys.SlotOutcome + (!slotted ? "none" : replaced != null ? "swap" : "empty"));
        foreach (var relic in offered)
            RunTally.Add(player, Keys.SlotOffered, relic);
        foreach (var relicId in slottedBefore)
        {
            RunTally.Add(player, Keys.SlotHeld + RunTally.Label(relicId));
            if (!relicId.Equals(replaced))
                RunTally.Add(player, Keys.SlotKept + RunTally.Label(relicId));
        }
    }

    /// <summary> Upgrade sources that aren't a model. </summary>
    public static class UpgradeSource
    {
        public const string Merchant = "merchant";
        public const string Unknown = "unknown";
    }

    /// <param name="source">"merchant", or the relic or event's id (<see cref="RunTally.Label(ModelId?)"/>).</param>
    public static void SlottedRelicUpgraded(Player player, ModelId relicId, string? source)
    {
        RunTally.Add(player, Keys.SlottedUpgrade + RunTally.Label(relicId));
        RunTally.Add(player, Keys.SlottedUpgradeSource + (source ?? UpgradeSource.Unknown));
    }

    /// <param name="source">As for <see cref="SlottedRelicUpgraded"/>.</param>
    public static void RelicUpgraded(RelicModel relic, string? source)
    {
        RunTally.Add(relic.Owner, Keys.RelicUpgrade, relic);
        RunTally.Add(relic.Owner, Keys.RelicUpgradeSource + (source ?? UpgradeSource.Unknown));
    }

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

    /// <summary> A Mushroom debuff The Mycologist offered to prune (remove) or cultivate (boost). Its pick is an <see cref="EventPick(Player?, ModelId, string, ModelId?)"/>. </summary>
    public static void MycologistOffered(Player? player, bool prune, ModelId effectId) =>
        RunTally.Add(player, $"{Keys.MycologistOffered}{(prune ? "prune" : "cultivate")}:{RunTally.Label(effectId)}");

    // --- Labels: fixed strings, so renaming an enum value doesn't split the data ---

    private static string TransferLabel(TransferKind kind) => kind switch
    {
        TransferKind.Damage => "damage",
        TransferKind.Block => "block",
        TransferKind.Energy => "energy",
        _ => "unknown",
    };

    private static string CooldownLabel(CooldownType type) => type switch
    {
        CooldownType.Current => "current",
        CooldownType.Max => "max",
        _ => "unknown",
    };

    // RoomType is the game's enum, so its names are the game's to keep stable
    private static string RoomLabel(AbstractRoom? room) => room?.RoomType.ToString().ToLowerInvariant() ?? "unknown";
}
