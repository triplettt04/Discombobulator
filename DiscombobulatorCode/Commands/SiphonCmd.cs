using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class SiphonCmd
{
    private const string TargetScenePath = "res://Discombobulator/scenes/slotted_relic_select.tscn";
    private static bool _playedCardsTucked;
    
    /// <summary>
    /// Siphon <paramref name="amount"/> times. Each time, the player picks one ready slotted relic
    /// and its siphon effect resolves before the next pick. Stops early when no slotted relic is ready.
    /// </summary>
    public static async Task Siphon(
        decimal amount,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source
    )
    {
        try
        {
            for (int i = 0; i < amount; i++)
            {
                var chosen = await SelectReadyRelic(choiceContext, player, amount - i);
                if (chosen == null)
                    return;

                await chosen.Siphon(choiceContext);
            }
        }
        finally
        {
            RestorePlayedCards();
            UnlockHandInput();
        }
    }
    
    private static async Task<DiscombobulatorSlottedRelic?> SelectReadyRelic(
        PlayerChoiceContext context,
        Player player,
        decimal remaining)
    {
        if (CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState == null)
            return null;

        var readyRelics = player.PlayerCombatState.OrbQueue.Orbs
            .OfType<DiscombobulatorSlottedRelic>()
            .Where(r => r.CurrentCooldown == 0)
            .ToList();

        if (readyRelics.Count == 0)
        {
            //TODO: Show a thinking state that there are no available relics to siphon
            return null;
        }
        
        if (readyRelics.Count == 1)
        {
            FlashAutoChosen(readyRelics[0]);
            await SiphonTiming.WaitAfterAutoPick();
            return readyRelics[0];
        }

        bool isLocalChooser = LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay;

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
                index = await WaitForLocalClick(player, readyRelics, remaining);
                synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndex(index));
            }
            else
            {
                index = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndex();
            }

            if (index < 0 || index >= readyRelics.Count)
            {
                Log.Warn($"Siphon choice index {index} out of range ({readyRelics.Count} ready relics)");
                return null;
            }

            return readyRelics[index];
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }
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
        List<DiscombobulatorSlottedRelic> readyRelics,
        decimal remaining)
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
            for (int i = 0; i < readyRelics.Count; i++)
            {
                var relic = readyRelics[i];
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

            ShowPrompt(remaining);
            TuckPlayedCardsAway();
            LockHandInput();
            return await selection.Task;
        }
        finally
        {
            HidePrompt();
            foreach (var target in targets)
            {
                target.Deactivate();
                target.QueueFree();
            }
        }
    }
    
    private static void ShowPrompt(decimal remaining)
    {
        var header = NPlayerHand.Instance?._selectionHeader;
        if (header == null || !GodotObject.IsInstanceValid(header))
            return;

        header.Text = "[center]" + CardSelectorPrefsExtension.SiphonSelectionPrompt(remaining).GetFormattedText() + "[/center]";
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

    private static NPlayerHand.Mode? _modeBeforeSiphon;

    /// <summary>
    /// Blocks playing cards and ending the turn until every Siphon pick (and its effect) is done
    /// </summary>
    private static void LockHandInput()
    {
        var hand = NPlayerHand.Instance;
        if (hand == null || hand.CurrentMode == NPlayerHand.Mode.None)
            return;

        _modeBeforeSiphon ??= hand.CurrentMode;
        hand.CurrentMode = NPlayerHand.Mode.None;
        RefreshEndTurnButton();
    }

    private static void UnlockHandInput()
    {
        if (_modeBeforeSiphon is not { } previous)
            return;
        _modeBeforeSiphon = null;

        var hand = NPlayerHand.Instance;
        if (hand == null || !GodotObject.IsInstanceValid(hand))
            return;

        // Only undo our own lock; leave any mode something else has set since.
        if (hand.CurrentMode == NPlayerHand.Mode.None)
            hand.CurrentMode = previous;
        RefreshEndTurnButton();
    }

    private static void RefreshEndTurnButton()
    {
        var button = NCombatRoom.Instance?.Ui?.EndTurnButton;
        if (button != null && GodotObject.IsInstanceValid(button))
            button.RefreshEnabled();
    }
}
