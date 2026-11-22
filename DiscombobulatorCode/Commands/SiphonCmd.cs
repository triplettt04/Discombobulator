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

    public static List<DiscombobulatorSlottedRelic> GetSlottedRelics(Player player, bool ignoreCooldown)
    {
        return ignoreCooldown ? 
            player.PlayerCombatState.OrbQueue.Orbs
                .OfType<DiscombobulatorSlottedRelic>()
                .Where(r => !r.IsSiphoning)
                .ToList()
            : player.PlayerCombatState.OrbQueue.Orbs
            .OfType<DiscombobulatorSlottedRelic>()
            .Where(IsReady)
            .ToList();
    }
        
    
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
        try
        {
            for (int i = 0; i < amount; i++)
            {
                var chosen = await SelectSlottedRelic(
                    choiceContext,
                    player,
                    IsReady,
                    CardSelectorPrefsExtension.SiphonSelectionPrompt(amount - i),
                    "NO_SIPHONABLE_RELICS",
                    random);
                if (chosen == null)
                    return;

                await chosen.Siphon(choiceContext, source);
            }
        }
        finally
        {
            EndLocalSelection(player);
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

        var readyRelics = GetSlottedRelics(player, ignoreCooldown);

        if (readyRelics.Count == 0)
        {
            ThinkCmd.Play(new LocString("combat_messages", "NO_SIPHONABLE_RELICS"), player.Creature, 2.0);
            return;
        }

        foreach (var readyRelic in readyRelics)
        {
            await readyRelic.Siphon(choiceContext, source);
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
        try
        {
            // No "no relics" bubble for cooldowns: it fires too often to be useful.
            var chosen = await SelectSlottedRelic(
                choiceContext,
                player,
                r => CanReduceCooldown(r, type),
                CardSelectorPrefsExtension.CooldownSelectionPrompt(amount, type),
                null,
                random);
            if (chosen == null)
                return;

            ReduceCooldown(chosen, type, (int)amount);
        }
        finally
        {
            EndLocalSelection(player);
        }
    }

    public static Task CooldownAll(
        decimal amount,
        CooldownType type,
        Player player
    )
    {
        // ignoreCooldown: true — every slotted relic, not just the ones already at 0.
        var slottedRelics = GetSlottedRelics(player, true);
        foreach (var slottedRelic in slottedRelics)
        {
            ReduceCooldown(slottedRelic, type, (int)amount);
        }

        return Task.CompletedTask;
    }

    /// <summary> Whether a slotted relic can be Siphoned (also used by SiphonReadyPreview). </summary>
    public static bool IsReady(DiscombobulatorSlottedRelic relic) => relic.CurrentCooldown == 0 && !relic.IsSiphoning;

    public static bool IsCounterDebuff(PowerModel power) =>
        power.Type == PowerType.Debuff && power.StackType == PowerStackType.Counter;

    public static bool CanReduceCooldown(DiscombobulatorSlottedRelic relic, CooldownType type) =>
        GetCooldown(relic, type) > 0;

    private static int GetCooldown(DiscombobulatorSlottedRelic relic, CooldownType type) =>
        type == CooldownType.Max ? relic.MaxCooldown : relic.CurrentCooldown;

    private static void ReduceCooldown(DiscombobulatorSlottedRelic relic, CooldownType type, int amount)
    {
        if (type == CooldownType.Max)
        {
            relic.MaxCooldown = Math.Max(relic.MaxCooldown - amount, 0);
            relic.CurrentCooldown = Math.Min(relic.CurrentCooldown, relic.MaxCooldown);
        }
        else
        {
            relic.CurrentCooldown = Math.Max(relic.CurrentCooldown - amount, 0);
        }

        // Refresh the orb's max/current cooldown labels.
        SlottedRelicNodes.FindOrb(relic)?.UpdateVisuals(isEvoking: false);
    }
    
    private static async Task<DiscombobulatorSlottedRelic?> SelectSlottedRelic(
        PlayerChoiceContext context,
        Player player,
        Func<DiscombobulatorSlottedRelic, bool> filter,
        LocString prompt,
        string? noneMessageKey,
        bool random = false)
    {
        if (CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState == null)
            return null;

        var candidates = player.PlayerCombatState.OrbQueue.Orbs
            .OfType<DiscombobulatorSlottedRelic>()
            .Where(filter)
            .ToList();

        if (candidates.Count == 0)
        {
            if (noneMessageKey != null)
                ThinkCmd.Play(new LocString("combat_messages", noneMessageKey), player.Creature, 2.0);
            return null;
        }

        if (random || candidates.Count == 1)
        {
            var picked = candidates.Count == 1
                ? candidates[0]
                : player.RunState.Rng.CombatTargets.NextItem(candidates)!;
            FlashAutoChosen(picked);
            // TODO: Delete? await SiphonTiming.WaitAfterAutoPick();
            return picked;
        }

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

        try
        {
            int index;
            if (isLocalChooser)
            {
                index = await WaitForLocalClick(player, candidates, prompt);
                synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndex(index));
            }
            else
            {
                index = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndex();
            }

            if (index < 0 || index >= candidates.Count)
            {
                Log.Warn($"Slotted relic choice index {index} out of range ({candidates.Count} candidates)");
                return null;
            }

            return candidates[index];
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }
    }

    private static bool IsLocalChooser(Player player) =>
        LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay;

    /// <summary> Undoes the card tuck and hand lock from a local relic selection. </summary>
    private static void EndLocalSelection(Player player)
    {
        if (!IsLocalChooser(player))
            return;

        RestorePlayedCards();
        UnlockHandInput();
    }
    
    private static void FlashAutoChosen(DiscombobulatorSlottedRelic relic)
    {
        NOrb? nOrb = SlottedRelicNodes.FindOrb(relic);
        if (nOrb?._outline is not { } outline || !GodotObject.IsInstanceValid(outline) || !nOrb.IsInsideTree())
            return;

        var glow = new OutlineGlow(nOrb, outline, tintSource: true);
        glow.Start(OutlineGlow.HoverColor);
        nOrb.GetTree().CreateTimer(SiphonTiming.AutoPickGlowSeconds).Timeout += glow.Stop;
    }
    
    private static async Task<int> WaitForLocalClick(
        Player player,
        List<DiscombobulatorSlottedRelic> candidates,
        LocString prompt)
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
                target.Selected += _ =>
                {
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
            EndControllerPick(orbManager);
            HidePrompt();
            foreach (var target in targets)
            {
                target.Deactivate();
                target.QueueFree();
            }
        }
    }

    /// <summary> The orbs that can be picked while a local relic pick is open (for <see cref="PickFocusedControl"/>). </summary>
    private static List<NOrb>? _pickOrbs;
    private static NOrb? _lastPickFocus;
    private static readonly List<(NOrb Orb, Callable OnFocus)> PickFocusCallbacks = [];

    /// <summary>
    /// Keyboard/controller, like the base game's card targeting (NControllerCardPlay): restrict navigation to the
    /// pickable orbs, link them left/right, and focus the first one. Space/A on an orb picks it (SlottedRelicSelect).
    /// </summary>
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

        // Hand and creatures off; then the local player's orbs back on (the whitelist only takes hitboxes).
        NCombatRoom.Instance?.RestrictControllerNavigation([]);
        orbManager.SetFocusBehaviorRecursive(Control.FocusBehaviorRecursiveEnum.Inherited);
        SlottedRelicSelect.LinkFocus(orbs);
        orbs[0].TryGrabFocus();
    }

    private static void EndControllerPick(NOrbManager orbManager)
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
    
    private static void ShowPrompt(LocString prompt)
    {
        var header = NPlayerHand.Instance?._selectionHeader;
        if (header == null || !GodotObject.IsInstanceValid(header))
            return;

        header.Text = "[center]" + prompt.GetFormattedText() + "[/center]";
        header.Visible = true;
    }

    private static void HidePrompt()
    {
        var hand = NPlayerHand.Instance;
        var header = hand?._selectionHeader;
        // Don't hide it out from under a real hand selection (e.g. one opened by a siphoned relic's effect).
        if (header == null || !GodotObject.IsInstanceValid(header) || hand!.IsInCardSelection)
            return;

        header.Visible = false;
    }

    /// <summary> Shrinks the card being played to the side using the base game's peek animation. </summary>
    private static void TuckPlayedCardsAway()
    {
        if (_playedCardsTucked)
            return;

        var ui = NCombatRoom.Instance?.Ui;
        var peek = NPlayerHand.Instance?.PeekButton;
        // If the player is genuinely peeking, the cards are already tucked away.
        if (ui == null || peek == null || peek.IsPeeking)
            return;

        peek.IsPeeking = true;
        try
        {
            ui.OnPeekButtonToggled(peek);
        }
        finally
        {
            peek.IsPeeking = false;
        }
        _playedCardsTucked = true;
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

    /// <summary>
    /// True from the first Siphon pick until the Siphon (and its effect) finishes.
    /// Patches use this to block potions and the End Turn button, like a hand card selection does.
    /// </summary>
    public static bool IsLockingInput { get; private set; }

    /// <summary>
    /// Blocks playing cards, using potions and ending the turn until every Siphon pick (and its effect) is done.
    /// The hand and End Turn dim the way the base game does on the enemy turn; potions only have Use disabled,
    /// like the base game (see SiphonPotionLockPatch).
    /// </summary>
    private static void LockHandInput()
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
            hand.AnimDisable();
            RefreshHandGlow(hand);
        }

        RefreshEndTurnButton();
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

            // Let the base game decide whether the hand should stay dimmed (e.g. the enemy turn started).
            if (hand._combatState is { } state)
                hand.UpdateHandDisabledState(state);
            else
                hand.AnimEnable();
            RefreshHandGlow(hand);
        }
        _modeBeforeSiphon = null;

        RefreshEndTurnButton();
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
