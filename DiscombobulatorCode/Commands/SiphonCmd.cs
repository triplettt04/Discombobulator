using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class SiphonCmd
{
    private const string TargetScenePath = "res://Discombobulator/scenes/slotted_relic_select.tscn";
    private static bool _playedCardsTucked;
    private static NPlayerHand.Mode? _modeBeforeSiphon;

    public static List<DiscombobulatorSlottedRelic> GetSlottedRelics(Player player, bool ignoreCooldown, AbstractModel? source = null)
    {
        return player.PlayerCombatState == null ? [] : ignoreCooldown ? 
            player.PlayerCombatState.OrbQueue.Orbs
                .OfType<DiscombobulatorSlottedRelic>()
                .Where(r => !r.IsSiphoning && !IsSelf(r, source))
                .ToList()
            : player.PlayerCombatState.OrbQueue.Orbs
            .OfType<DiscombobulatorSlottedRelic>()
            .Where(r => IsReady(r) && !IsSelf(r, source))
            .ToList();
    }

    /// <summary> Whether <paramref name="relic"/> is the <paramref name="source"/> acting on slotted relics: it can't target itself. </summary>
    private static bool IsSelf(DiscombobulatorSlottedRelic relic, AbstractModel? source) =>
        source != null && ReferenceEquals(relic, source);
        
    
    /// <summary>
    /// Siphon <paramref name="amount"/> times. Each time, the player picks one ready slotted relic
    /// and its siphon effect resolves before the next pick. Stops early when no slotted relic is ready.
    /// </summary>
    public static async Task Siphon(
        decimal amount,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool random = false
    )
    {
        // Return any card the source already had the player pick, so it isn't still up during the Siphoned relics' picks.
        source.InvokeExecutionFinished();

        using var chain = BeginChain(player);
        for (int i = 0; i < amount; i++)
        {
            var (chosen, pick) = await SelectSlottedRelic(
                choiceContext,
                player,
                r => IsReady(r) && !IsSelf(r, source),
                CardSelectorPrefsExtension.SiphonSelectionPrompt(amount - i),
                "NO_SIPHONABLE_RELICS",
                OutlineGlow.HoverColor,
                random: random);
            if (chosen == null)
            {
                // Every Siphon still to come is lost too: none of them would find a ready relic either
                if (IsInLiveCombat(player))
                    Analytics.ModAnalytics.SiphonFizzled(player, source, (int)Math.Ceiling(amount - i));
                return;
            }

            await chosen.Siphon(choiceContext, source, pick: pick);
        }
    }

    public static async Task SiphonAll(
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool ignoreCooldown = false
    )
    {
        if (CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState == null)
            return;

        var readyRelics = GetSlottedRelics(player, ignoreCooldown, source);

        if (readyRelics.Count == 0)
        {
            Analytics.ModAnalytics.SiphonFizzled(player, source, 1);
            ThinkCmd.Play(new LocString("combat_messages", "NO_SIPHONABLE_RELICS"), player.Creature, SiphonTiming.NothingToChooseThinkSeconds);
            return;
        }

        // Same as in Siphon: return cards the source already had the player pick.
        source.InvokeExecutionFinished();

        // One chain across every relic, so picks opened by their effects count together.
        using var chain = BeginChain(player);
        foreach (var readyRelic in readyRelics)
        {
            await readyRelic.Siphon(choiceContext, source, ignoreCooldown, Analytics.ModAnalytics.SiphonPick.All);
        }
    }
    
    public static async Task Cooldown(
        decimal amount,
        CooldownType type,
        bool random,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source
    )
    {
        using var chain = BeginChain(player);
        DiscombobulatorSlottedRelic? chosen;
        string pick;
        try
        {
            (chosen, pick) = await SelectSlottedRelic(
                choiceContext,
                player,
                r => CanReduceCooldown(r, type) && !IsSelf(r, source),
                CardSelectorPrefsExtension.CooldownSelectionPrompt(amount, type),
                null,
                OutlineGlow.CooldownColor,
                // Hovering a relic previews its new cooldown numbers.
                (orb, relic, on) =>
                {
                    if (on)
                        CooldownPreview.Show(orb, relic, type, (int)amount);
                    else
                        CooldownPreview.Hide(orb);
                },
                random);
        }
        finally
        {
            CooldownPreview.HideAll();
        }

        if (chosen == null)
        {
            if (IsInLiveCombat(player))
                Analytics.ModAnalytics.CooldownFizzled(player, source);
            return;
        }

        bool changed = ReduceCooldown(chosen, type, (int)amount, source);

        // Inside an outer chain, a Siphon or another pick may follow at once and hide the Cooldown glow (a Siphon turns
        // it gold, a pick suspends it). The player didn't choose this relic, so let them see which one it was first.
        if (changed && pick != Analytics.ModAnalytics.SiphonPick.Chosen && IsNestedInChain(player))
            await SiphonTiming.WaitAfterAutoPick();
    }

    /// <summary> Whether the command running now (which opened a chain itself) is part of a larger one. </summary>
    private static bool IsNestedInChain(Player player) =>
        Chains.TryGetValue(player, out var chain) && chain.Depth > 1;

    /// <summary> Per-player state for the Siphon/Cooldown chain currently resolving (see <see cref="BeginChain"/>). </summary>
    private sealed class SiphonChain(object? combat)
    {
        public readonly object? Combat = combat;
        public int Depth;

        /// <summary> Set once any pick in the chain was made by the player; every later pick then asks too. </summary>
        public bool HasAsked;
    }

    private static readonly Dictionary<Player, SiphonChain> Chains = new();

    /// <summary>
    /// Groups Siphon/Cooldown picks into one chain, including ones nested inside a siphoned relic's effect
    /// or its after-siphon hooks. Within a chain:
    /// <list type="bullet">
    /// <item>A lone candidate is only auto-picked while every earlier pick in the chain was automatic too;
    /// once the player has been asked, later picks always ask (even with one candidate).</item>
    /// <item>The input lock from the first asked pick stays on until the outermost chain ends,
    /// so cards/potions generated mid-chain can't be played (or glow) between picks.</item>
    /// </list>
    /// Siphon and Cooldown open one themselves; wrap several calls that should act as one chain
    /// (e.g. a card that Cools down then Siphons) in an outer <c>using (SiphonCmd.BeginChain(player))</c>.
    /// The state is per player and only depends on the commands run, so it stays in sync in multiplayer.
    /// </summary>
    public static IDisposable BeginChain(Player player)
    {
        object? combat = player.Creature.CombatState;
        if (Chains.TryGetValue(player, out var stale) && stale.Combat != combat && IsLocalChooser(player))
        {
            Log.Warn("Siphon: found a chain left over from an earlier combat, clearing its input lock");
            ClearLocalLock(restoreUi: false);
        }

        if (!Chains.TryGetValue(player, out var chain) || chain.Combat != combat)
        {
            // A chain that never ended (e.g. combat ended mid-Siphon) may have left discards behind.
            FlushDeferredDiscards(player);
            Chains[player] = chain = new SiphonChain(combat);
        }

        chain.Depth++;
        return new ChainScope(player, chain);
    }

    private sealed class ChainScope(Player player, SiphonChain chain) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            if (--chain.Depth > 0)
                return;

            if (Chains.TryGetValue(player, out var current) && current == chain)
                Chains.Remove(player);
            FlushDeferredDiscards(player);
            EndLocalSelection(player);
        }
    }

    public static Task CooldownAll(
        decimal amount,
        CooldownType type,
        Player player,
        AbstractModel source
    )
    {
        // ignoreCooldown: true — every slotted relic, not just the ones already at 0.
        var slottedRelics = GetSlottedRelics(player, true, source);
        bool changedAny = false;
        foreach (var slottedRelic in slottedRelics)
        {
            changedAny |= ReduceCooldown(slottedRelic, type, (int)amount, source);
        }
        if (!changedAny && amount > 0 && IsInLiveCombat(player))
            Analytics.ModAnalytics.CooldownFizzled(player, source);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Raises the current cooldown of every slotted relic by <paramref name="amount"/>, up to its max cooldown.
    /// </summary>
    public static Task IncreaseCooldownAll(
        decimal amount,
        Player player,
        AbstractModel source
    )
    {
        foreach (var slottedRelic in GetSlottedRelics(player, true, source))
        {
            ChangeCooldown(slottedRelic, CooldownType.Current, (int)amount, source);
        }

        return Task.CompletedTask;
    }

    /// <summary> Whether a slotted relic can be Siphoned (also used by SiphonReadyPreview). </summary>
    public static bool IsReady(DiscombobulatorSlottedRelic relic) => relic.CurrentCooldown == 0 && !relic.IsSiphoning;

    public static bool IsCounterDebuff(PowerModel power) =>
        power is { Type: PowerType.Debuff, StackType: PowerStackType.Counter };

    public static bool CanReduceCooldown(DiscombobulatorSlottedRelic relic, CooldownType type) =>
        GetCooldown(relic, type) > 0 && !relic.HasInfiniteCooldown;

    private static int GetCooldown(DiscombobulatorSlottedRelic relic, CooldownType type) =>
        type == CooldownType.Max ? relic.MaxCooldown : relic.CurrentCooldown;

    public static bool CanIncreaseCooldown(DiscombobulatorSlottedRelic relic) =>
        !relic.HasInfiniteCooldown && relic.CurrentCooldown < relic.MaxCooldown;

    private static bool ReduceCooldown(DiscombobulatorSlottedRelic relic, CooldownType type, int amount, AbstractModel source) =>
        ChangeCooldown(relic, type, -amount, source);

    /// <summary> Combat is on and not ending, so a Siphon or Cooldown that found nothing really was wasted. </summary>
    private static bool IsInLiveCombat(Player player) =>
        !CombatManager.Instance.IsOverOrEnding && player.PlayerCombatState != null;

    /// <summary>
    /// Changes a relic's cooldown by <paramref name="delta"/> (negative reduces). The current cooldown never drops
    /// below 0, and an increase never takes it above the max cooldown. An increase also never lowers a current
    /// cooldown that a Siphon modifier already pushed above the max. Returns whether the cooldown changed.
    /// </summary>
    private static bool ChangeCooldown(DiscombobulatorSlottedRelic relic, CooldownType type, int delta, AbstractModel source)
    {
        if (delta == 0 || (delta > 0 && relic.HasInfiniteCooldown))
            return false;

        int before = GetCooldown(relic, type);
        if (type == CooldownType.Max)
        {
            relic.MaxCooldown = Math.Max(relic.MaxCooldown + delta, 0);
            relic.CurrentCooldown = Math.Min(relic.CurrentCooldown, relic.MaxCooldown);
        }
        else if (delta < 0)
        {
            relic.CurrentCooldown = Math.Max(relic.CurrentCooldown + delta, 0);
        }
        else
        {
            relic.CurrentCooldown = Math.Max(relic.CurrentCooldown,
                Math.Min(relic.CurrentCooldown + delta, relic.MaxCooldown));
        }

        int change = GetCooldown(relic, type) - before;
        Analytics.ModAnalytics.CooldownChanged(relic.Owner, relic.RelicId, type, change, source);

        // Refresh the orb's max/current cooldown labels.
        SlottedRelicNodes.FindOrb(relic)?.UpdateVisuals(isEvoking: false);
        if (change != 0)
            SlottedRelicHighlight.FlashCooldown(relic);
        return change != 0;
    }
    
    /// <returns>The relic picked (null for none), and how: <see cref="Analytics.ModAnalytics.SiphonPick"/>.</returns>
    private static async Task<(DiscombobulatorSlottedRelic? Relic, string Pick)> SelectSlottedRelic(
        PlayerChoiceContext context,
        Player player,
        Func<DiscombobulatorSlottedRelic, bool> filter,
        LocString prompt,
        string? noneMessageKey,
        Color hoverColor,
        Action<NOrb, DiscombobulatorSlottedRelic, bool>? onHighlight = null,
        bool random = false)
    {
        if (CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState == null)
            return (null, "");

        var candidates = player.PlayerCombatState.OrbQueue.Orbs
            .OfType<DiscombobulatorSlottedRelic>()
            .Where(filter)
            .ToList();

        if (candidates.Count == 0)
        {
            if (noneMessageKey != null)
                ThinkCmd.Play(new LocString("combat_messages", noneMessageKey), player.Creature, SiphonTiming.NothingToChooseThinkSeconds);
            return (null, "");
        }

        Chains.TryGetValue(player, out var chain);
        if (random || (candidates.Count == 1 && chain is not { HasAsked: true }))
        {
            var picked = candidates.Count == 1
                ? candidates[0]
                : player.RunState.Rng.CombatTargets.NextItem(candidates)!;
            return (picked, candidates.Count == 1 ? Analytics.ModAnalytics.SiphonPick.Auto : Analytics.ModAnalytics.SiphonPick.Random);
        }

        if (chain != null)
            chain.HasAsked = true;

        bool isLocalChooser = IsLocalChooser(player);

        // Same as CardSelectCmd.ShouldSelectLocalCard (private in the base game)
        if (isLocalChooser)
            NPlayerHand.Instance?.CancelAllCardPlay();

        // Same as CardSelectCmd.UndoEndTurnIfNecessary (private in the base game)
        if (CombatManager.Instance.IsPlayerReadyToEndTurn(player) &&
            player.Creature.CombatState != null &&
            player.Creature.CombatState.CurrentSide == CombatSide.Player)
            CombatManager.Instance.TryUndoReadyToEndTurn(player);

        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(player);
        await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.CancelPlayCardActions);

        List<int> choice;
        try
        {
            if (isLocalChooser)
            {
                int picked = await WaitForLocalClick(player, candidates, prompt, hoverColor, onHighlight);
                choice = [picked, .. TakeDeferredDiscardSlots(player)];
                synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndexes(choice));
            }
            else
            {
                choice = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndexes() ?? [];
            }
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }

        await DiscardPotionSlots(player, choice.Skip(1));

        int index = choice.Count > 0 ? choice[0] : -1;
        if (index < 0 || index >= candidates.Count)
        {
            Log.Warn($"Slotted relic choice index {index} out of range ({candidates.Count} candidates)");
            return (null, "");
        }

        return (candidates[index], Analytics.ModAnalytics.SiphonPick.Chosen);
    }

    /// <summary> Potions the local player discarded while a Siphon had input locked, not yet sent. </summary>
    private static readonly List<PotionModel> DeferredDiscards = [];

    /// <summary>
    /// A potion discard is normally its own queued action, so it would only run once the card/potion doing the Siphon
    /// finishes. While the local player's Siphon has input locked, hold the discard instead and send it with the next
    /// relic pick, which applies it (on every peer) before the picked relic's effect. Discards left over when the chain
    /// ends are enqueued as normal discard actions. Returns false if the discard should go through the normal way.
    /// </summary>
    internal static bool TryDeferDiscard(PotionModel potion)
    {
        Player owner = potion.Owner;
        if (!IsLockingInput || !IsLocalChooser(owner) || !Chains.ContainsKey(owner))
            return false;
        if (owner.GetPotionSlotIndex(potion) < 0 || DeferredDiscards.Contains(potion))
            return false;

        DeferredDiscards.Add(potion);
        return true;
    }

    /// <summary>
    /// Slot indexes of the deferred discards. Taken while the action is paused at the pick, so the belt matches what
    /// every other peer sees at the same point.
    /// </summary>
    private static List<int> TakeDeferredDiscardSlots(Player player)
    {
        var slots = DeferredDiscards
            .Where(p => p.Owner == player)
            .Select(player.GetPotionSlotIndex)
            .Where(i => i >= 0)
            .Distinct()
            .ToList();
        DeferredDiscards.RemoveAll(p => p.Owner == player);
        return slots;
    }

    private static async Task DiscardPotionSlots(Player player, IEnumerable<int> slots)
    {
        foreach (int slot in slots)
        {
            if (slot < 0 || slot >= player.PotionSlots.Count || player.PotionSlots[slot] is not { } potion)
                continue;

            Log.Info($"Player {player.NetId} discarding potion {potion.Id.Entry} during Siphon");
            await PotionCmd.Discard(potion);
        }
    }

    /// <summary> Sends any still-deferred discards as normal discard actions. </summary>
    private static void FlushDeferredDiscards(Player player)
    {
        if (!IsLocalChooser(player))
            return;

        foreach (int slot in TakeDeferredDiscardSlots(player))
        {
            var action = new DiscardPotionGameAction(player, (uint)slot, CombatManager.Instance.IsInProgress);
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
        }
    }

    internal static bool IsLocalChooser(Player player) =>
        LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay;

    /// <summary> Undoes the card tuck and hand lock from a local relic selection. </summary>
    private static void EndLocalSelection(Player player)
    {
        if (!IsLocalChooser(player))
            return;

        RestorePlayedCards();
        UnlockHandInput();
    }
    
    private static async Task<int> WaitForLocalClick(
        Player player,
        List<DiscombobulatorSlottedRelic> candidates,
        LocString prompt,
        Color hoverColor,
        Action<NOrb, DiscombobulatorSlottedRelic, bool>? onHighlight)
    {
        var orbManager = NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager;
        if (orbManager == null)
        {
            Log.Warn("Siphon: orb manager not found, auto-selecting first ready relic");
            return 0;
        }

        List<NOrb> orbs = Traverse.Create(orbManager).Field<List<NOrb>>("_orbs").Value;

        var targetScene = GD.Load<PackedScene>(TargetScenePath);
        var targets = new List<SlottedRelicSelect>();
        var selection = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool closed = false;
        var highlightPause = SlottedRelicHighlight.Suspend();

        void Close(bool restoreUi)
        {
            if (closed)
                return;
            closed = true;

            EndControllerPick(orbManager, restoreUi);
            if (restoreUi)
                HidePrompt();
            foreach (var target in targets)
            {
                if (!GodotObject.IsInstanceValid(target))
                    continue;
                target.Deactivate();
                target.QueueFree();
            }
            highlightPause.Dispose();
        }

        // If the combat ends while this pick is open, ResetLocalState closes it without completing it (see there).
        Action<bool> abandon = Close;
        _abandonLocalPick = abandon;

        try
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                var relic = candidates[i];
                NOrb? nOrb = orbs.FirstOrDefault(o => o.Model == relic);
                if (nOrb == null)
                    continue;

                int relicIndex = i;
                var target = targetScene.Instantiate<SlottedRelicSelect>();
                target.Initialize(nOrb);
                target.HoverColor = hoverColor;
                if (onHighlight != null)
                    target.Highlighted += on => onHighlight(nOrb, relic, on);
                target.Selected += _ =>
                {
                    if (!closed)
                        selection.TrySetResult(relicIndex);
                };

                nOrb.AddChild(target);
                target.Activate();
                targets.Add(target);
            }

            if (targets.Count == 0)
            {
                Log.Warn("Siphon: no orb nodes found for ready relics, auto-selecting first ready relic");
                return 0;
            }

            ShowPrompt(prompt);
            TuckPlayedCardsAway();
            LockHandInput();
            StartControllerPick(orbManager, targets);
            return await selection.Task;
        }
        finally
        {
            if (_abandonLocalPick == abandon)
                _abandonLocalPick = null;
            Close(restoreUi: true);
        }
    }

    /// <summary> Closes the open local relic pick without completing it (set while <see cref="WaitForLocalClick"/> waits). </summary>
    private static Action<bool>? _abandonLocalPick;

    /// <summary> The orbs that can be picked while a local relic pick is open (for <see cref="PickFocusedControl"/>). </summary>
    private static List<NOrb>? _pickOrbs;
    private static NOrb? _lastPickFocus;
    private static readonly List<(NOrb Orb, Callable OnFocus)> PickFocusCallbacks = [];

    private static void StartControllerPick(NOrbManager orbManager, List<SlottedRelicSelect> targets)
    {
        var orbs = targets.Select(t => t.Orb).OfType<NOrb>().ToList();
        if (orbs.Count == 0)
            return;

        _pickOrbs = orbs;
        _lastPickFocus = null;
        foreach (var orb in orbs)
        {
            var onFocus = Callable.From(() => _lastPickFocus = orb);
            orb.Connect(Control.SignalName.FocusEntered, onFocus);
            PickFocusCallbacks.Add((orb, onFocus));
        }

        NCombatRoom.Instance?.EnableControllerNavigation();
        orbManager.UpdateControllerNavigation();
        orbs[0].TryGrabFocus();
    }

    private static void EndControllerPick(NOrbManager orbManager, bool restoreUi = true)
    {
        if (_pickOrbs == null)
            return;

        bool hadFocus = _pickOrbs.Any(o => GodotObject.IsInstanceValid(o) && o.HasFocus());
        _pickOrbs = null;
        _lastPickFocus = null;
        foreach (var (orb, onFocus) in PickFocusCallbacks)
        {
            if (GodotObject.IsInstanceValid(orb) && orb.IsConnected(Control.SignalName.FocusEntered, onFocus))
                orb.Disconnect(Control.SignalName.FocusEntered, onFocus);
        }
        PickFocusCallbacks.Clear();

        // A pick dropped as a new combat is set up belongs to a room that is gone: leave the new one alone.
        if (!restoreUi)
            return;

        if (GodotObject.IsInstanceValid(orbManager))
            orbManager.UpdateControllerNavigation();
        NCombatRoom.Instance?.EnableControllerNavigation();
        // Back to the hand, like the base game after card targeting.
        if (hadFocus)
            ActiveScreenContext.Instance.FocusOnDefaultControl();
    }

    /// <summary> While a local relic pick is open, the orb focus should return to (e.g. after a tooltip/overlay). </summary>
    public static Control? PickFocusedControl =>
        _pickOrbs == null ? null
            : _lastPickFocus is { } last && GodotObject.IsInstanceValid(last) ? last
            : _pickOrbs.FirstOrDefault(GodotObject.IsInstanceValid);
    
    internal static void ShowPrompt(LocString prompt)
    {
        var header = NPlayerHand.Instance?._selectionHeader;
        if (header == null || !GodotObject.IsInstanceValid(header))
            return;

        header.Text = "[center]" + prompt.GetFormattedText() + "[/center]";
        header.Visible = true;
    }

    internal static void HidePrompt()
    {
        var hand = NPlayerHand.Instance;
        var header = hand?._selectionHeader;
        // Don't hide it out from under a real hand selection (e.g. one opened by a siphoned relic's effect).
        if (header == null || !GodotObject.IsInstanceValid(header) || hand!.IsInCardSelection)
            return;

        header.Visible = false;
    }

    /// <summary> Shrinks the card being played to the side using the base game's peek animation. </summary>
    internal static void TuckPlayedCardsAway()
    {
        if (_playedCardsTucked)
            return;

        var ui = NCombatRoom.Instance?.Ui;
        var peek = NPlayerHand.Instance?.PeekButton;
        // If the player is genuinely peeking, the cards are already tucked away.
        if (ui == null || peek == null || peek.IsPeeking)
            return;

        Marker2D marker = peek.CurrentCardMarker;
        Vector2 markerPosition = marker.Position;
        if (TuckPosition() is { } tuck)
            marker.GlobalPosition = tuck;

        peek.IsPeeking = true;
        try
        {
            ui.OnPeekButtonToggled(peek);
        }
        finally
        {
            peek.IsPeeking = false;
            marker.Position = markerPosition;
        }
        _playedCardsTucked = true;
    }

    /// <summary> Whether a Siphon pick has tucked the played cards away (see <see cref="TuckPlayedCardsAway"/>). </summary>
    internal static bool PlayedCardsTucked => _playedCardsTucked;

    /// <summary>
    /// Where <see cref="TuckPlayedCardsAway"/> puts the played cards: the hand's peek marker, moved clear of the local
    /// player's slotted relics. Peeking from a card-choice screen uses the same spot (see PeekButtonPlacementPatch).
    /// </summary>
    internal static Vector2? TuckPosition()
    {
        var ui = NCombatRoom.Instance?.Ui;
        var peek = NPlayerHand.Instance?.PeekButton;
        if (ui == null || peek == null || !GodotObject.IsInstanceValid(peek))
            return null;

        Vector2 marker = peek.CurrentCardMarker.GlobalPosition;
        return TuckPositionClearOfOrbs(ui, marker) ?? marker;
    }

    private const float TuckOrbMargin = 16f;

    /// <summary>
    /// Where the tucked cards should go so they don't cover the local player's slotted relics, or null if the peek
    /// marker is already clear. In singleplayer the marker sits left of the orbs, but in multiplayer the local creature
    /// is placed further left (and combat zoom varies), which can put the orbs right under it.
    /// </summary>
    private static Vector2? TuckPositionClearOfOrbs(NCombatUi ui, Vector2 markerGlobal)
    {
        var orbManager = NCombatRoom.Instance?.CreatureNodes
            .Select(n => n.OrbManager)
            .FirstOrDefault(m => m != null && GodotObject.IsInstanceValid(m) && m.IsLocal);
        if (orbManager == null)
            return null;

        var orbRects = Traverse.Create(orbManager).Field<List<NOrb>>("_orbs").Value
            .Where(o => GodotObject.IsInstanceValid(o) && o.IsVisibleInTree())
            // NOrb itself is zero-sized; its outline is the 60px ring the relic sits in.
            .Select(o => o._outline is { } outline && GodotObject.IsInstanceValid(outline)
                ? outline.GetGlobalRect()
                : new Rect2(o.GlobalPosition - new Vector2(30, 30), new Vector2(60, 60)))
            .ToList();
        if (orbRects.Count == 0)
            return null;
        Rect2 orbs = orbRects.Aggregate((a, b) => a.Merge(b)).Grow(TuckOrbMargin);

        // The largest card that will be tucked, at the peek animation's half scale.
        Vector2 halfSize = Vector2.Zero;
        foreach (var card in ui.PlayContainerCards)
        {
            if (!GodotObject.IsInstanceValid(card))
                continue;
            Vector2 scale = card.GetGlobalTransform().Scale.Abs();
            halfSize = halfSize.Max(NCard.defaultSize * scale * 0.25f);
        }
        if (halfSize == Vector2.Zero)
            return null;

        var cardRect = new Rect2(markerGlobal - halfSize, halfSize * 2);
        if (!cardRect.Intersects(orbs))
            return null;

        float x = orbs.Position.X - halfSize.X;
        // Keep it on screen; if there isn't room to the left, sit below the orbs instead.
        float minX = ui.GetViewportRect().Position.X + halfSize.X + TuckOrbMargin;
        if (x >= minX)
            return new Vector2(x, markerGlobal.Y);
        return new Vector2(markerGlobal.X, Mathf.Max(markerGlobal.Y, orbs.End.Y + halfSize.Y));
    }

    /// <summary> Undoes <see cref="TuckPlayedCardsAway"/> with the same base-game tween back to the original spots. </summary>
    private static void RestorePlayedCards()
    {
        if (!_playedCardsTucked)
            return;
        _playedCardsTucked = false;

        var ui = NCombatRoom.Instance?.Ui;
        var peek = NPlayerHand.Instance?.PeekButton;
        if (ui == null || peek == null || !GodotObject.IsInstanceValid(ui) || !GodotObject.IsInstanceValid(peek))
            return;

        ui.OnPeekButtonToggled(peek);
    }

    public static bool IsLockingInput { get; private set; }

    internal static void LockHandInput()
    {
        if (IsLockingInput)
            return;
        IsLockingInput = true;

        var hand = NPlayerHand.Instance;
        if (hand != null && GodotObject.IsInstanceValid(hand))
        {
            if (hand.CurrentMode != NPlayerHand.Mode.None)
            {
                _modeBeforeSiphon = hand.CurrentMode;
                hand.CurrentMode = NPlayerHand.Mode.None;
            }
            DimHandCards(hand, true);
            RefreshHandGlow(hand);
        }

        RefreshEndTurnButton();
    }
    
    public static void ReapplyHandLock(NPlayerHand hand)
    {
        if (!IsLockingInput || !GodotObject.IsInstanceValid(hand))
            return;

        if (hand.CurrentMode == NPlayerHand.Mode.Play)
        {
            _modeBeforeSiphon ??= NPlayerHand.Mode.Play;
            hand.CurrentMode = NPlayerHand.Mode.None;
        }
        DimHandCards(hand, true);
        RefreshHandGlow(hand);
    }

    private static void UnlockHandInput()
    {
        if (!IsLockingInput)
            return;
        IsLockingInput = false;

        var hand = NPlayerHand.Instance;
        if (hand != null && GodotObject.IsInstanceValid(hand))
        {
            // Only undo our own lock; leave any mode something else has set since.
            if (_modeBeforeSiphon is { } previous && hand.CurrentMode == NPlayerHand.Mode.None)
                hand.CurrentMode = previous;

            DimHandCards(hand, false);

            // Let the base game decide whether the hand should stay dimmed (e.g. the enemy turn started).
            if (hand._combatState is { } state)
                hand.UpdateHandDisabledState(state);
            else
                hand.AnimEnable();

            if (hand._isDisabled)
                hand.DisableControllerNavigation();
            RefreshHandGlow(hand);
        }
        _modeBeforeSiphon = null;

        RefreshEndTurnButton();
    }

    /// <summary>
    /// Drops every Siphon chain and the local input lock. Normally a chain's end undoes its lock, but a chain can be
    /// left hanging: if the combat ends while the local player is picking a relic (e.g. a teammate kills the last
    /// enemy in multiplayer), the game cancels the paused action and the pick is never answered. Without this the
    /// static lock would outlive the combat and keep End Turn disabled and the hand unlit in the next one.
    /// <para>The hanging pick is closed but not completed: completing it would resume the cancelled action, which
    /// would send its choice to the other players and run the picked relic's effect after the combat.</para>
    /// </summary>
    /// <param name="restoreUi">
    /// True when the combat room is still on screen (combat end): undo the hand dim, card tuck and prompt.
    /// False when a new combat is being set up: the old room is gone, so only the state is cleared.
    /// </param>
    public static void ResetLocalState(bool restoreUi)
    {
        // Discards held for a pick that will never be sent: send them on their own, like the end of a chain does.
        // Not on setup: the players they belonged to may be from before a reload.
        if (restoreUi)
        {
            foreach (var player in Chains.Keys.ToList())
                FlushDeferredDiscards(player);
        }
        DeferredDiscards.Clear();
        // Every peer runs this at the same point (combat end / setup), so the chains stay in sync.
        Chains.Clear();

        ClearLocalLock(restoreUi);
        CooldownPreview.HideAll();
        SlottedRelicHighlight.Clear();
    }

    /// <summary> Closes a hanging local relic pick and releases the input lock. Leaves the chains alone. </summary>
    private static void ClearLocalLock(bool restoreUi)
    {
        if (_abandonLocalPick is { } abandon)
        {
            _abandonLocalPick = null;
            Log.Info("Siphon: closing a relic pick whose chain will never finish");
            abandon(restoreUi);
        }

        if (restoreUi)
        {
            RestorePlayedCards();
            UnlockHandInput();
        }
        else
        {
            IsLockingInput = false;
            _modeBeforeSiphon = null;
            _playedCardsTucked = false;
            _handDimTween = null;
        }

        _cardsRestPosition = null;
    }

    private static Tween? _handDimTween;
    private static Vector2? _cardsRestPosition;

    /// <summary>
    /// Lowers and greys just the hand's cards, with the same offset, colour and timing as the base game's
    /// NPlayerHand.AnimDisable (enemy turn). Dimming the whole hand node would also lower and grey the selection
    /// header, which the Siphon prompt reuses.
    /// </summary>
    public static void DimHandCards(NPlayerHand hand, bool dim)
    {
        Control cards = hand.CardHolderContainer;
        if (cards == null || !GodotObject.IsInstanceValid(cards))
            return;
        if (dim == _cardsRestPosition.HasValue)
            return;

        if (dim)
        {
            _cardsRestPosition = cards.Position;
            hand.DisableControllerNavigation();
        }

        Vector2 rest = _cardsRestPosition!.Value;
        if (!dim)
        {
            _cardsRestPosition = null;
            if (!hand._isDisabled)
                hand.EnableControllerNavigation();
        }

        _handDimTween?.Kill();
        _handDimTween = cards.CreateTween().SetParallel();
        _handDimTween.TweenProperty(cards, "position", dim ? rest + NPlayerHand._disablePosition : rest, 0.2)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _handDimTween.TweenProperty(cards, "modulate", dim ? NPlayerHand._disableModulate : Colors.White, 0.2)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
    }

    /// <summary> Re-runs each hand card's glow check (SiphonHandGlowPatch hides it while locked). </summary>
    private static void RefreshHandGlow(NPlayerHand hand)
    {
        foreach (var holder in hand.Holders)
            holder.UpdateCard();
    }

    private static void RefreshEndTurnButton()
    {
        var button = NCombatRoom.Instance?.Ui?.EndTurnButton;
        if (button != null && GodotObject.IsInstanceValid(button))
            button.RefreshEnabled();
    }
}
