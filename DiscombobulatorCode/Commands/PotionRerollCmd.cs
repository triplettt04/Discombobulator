using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.Powers;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Commands;

public static class PotionRerollCmd
{
    public static async Task Reroll(PlayerChoiceContext choiceContext, Player player, AbstractModel source)
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return;

        // Keeps the hand/End Turn/potion lock on until the whole reroll (both picks) is done.
        using var chain = SiphonCmd.BeginChain(player);

        // The belt stays clickable above the choice screen: no use/discard popups until the swap is done,
        // or discarding the potion being rerolled would throw away its replacement instead.
        bool local = SiphonCmd.IsLocalChooser(player);
        if (local)
            _localRerolls++;
        try
        {
            await RerollInternal(choiceContext, player, source);
        }
        finally
        {
            if (local)
                _localRerolls--;
        }
    }

    /// <summary> Local rerolls in progress (from the belt pick until the new potion is procured). </summary>
    private static int _localRerolls;

    private static async Task RerollInternal(PlayerChoiceContext choiceContext, Player player, AbstractModel source)
    {
        PotionModel? oldPotion = await SelectPotion(choiceContext, player);
        if (oldPotion == null)
            return;

        List<PotionModel> options = GetRerollOptions(player, oldPotion);
        if (options.Count == 0)
            return;

        PotionModel? newPotion;
        if (player.Creature.HasPower<OverusePower>())
            newPotion = options[player.PlayerRng.GetRng(PlayerRngType.Transformations).NextInt(options.Count)];
        else
        {
            newPotion = await ChooseOption(choiceContext, player, options);
            Analytics.ModAnalytics.PotionRerollOptionsShown(player, options, newPotion);
        }
        if (newPotion == null)
            return;
        
        await ContraptionAnim.Play(player, ContraptionAnim.Reroll, 0.5f);

        // Defensive: if the old potion left the belt meanwhile, don't discard whatever now sits in its slot.
        int slotIndex = player.GetPotionSlotIndex(oldPotion);
        if (slotIndex >= 0)
            await PotionCmd.Discard(oldPotion);
        await PotionCmd.TryToProcure(newPotion, player, slotIndex);
        Analytics.ModAnalytics.PotionRerolled(player, oldPotion, newPotion, source);
    }

    // --- Options ---

    /// <summary>
    /// Distinct random potions (never the one being rerolled), rolled like Entropic Brew: out-of-combat pool, the
    /// player's NonCombatGeneration RNG and the base game's potion rarity odds. As many as a card Reroll offers.
    /// </summary>
    public static List<PotionModel> GetRerollOptions(Player player, PotionModel oldPotion)
    {
        int count = player.Creature.HasPower<GardeningGlovesPower>()
            ? GardeningGlovesPower.Options
            : RerollModifier.DefaultCardSelection;
        bool rigged = player.Creature.HasPower<RiggedSystemPower>();
        Rng rng = player.PlayerRng.NonCombatGeneration;

        List<PotionModel> pool = PotionFactory.GetPotionOptions(player)
            .Where(p => p.Id != oldPotion.Id &&
                        p.Rarity is PotionRarity.Common or PotionRarity.Uncommon or PotionRarity.Rare)
            .Distinct()
            .ToList();

        // Rigged System: no Commons, unless that would leave nothing to offer.
        if (rigged && pool.Any(p => p.Rarity != PotionRarity.Common))
            pool.RemoveAll(p => p.Rarity == PotionRarity.Common);
        else
            rigged = false;

        var options = new List<PotionModel>();
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            PotionRarity rarity;
            do
            {
                float roll = rng.NextFloat();
                rarity = roll <= PotionFactory._rareThreshold ? PotionRarity.Rare
                    : roll <= PotionFactory._uncommonThreshold ? PotionRarity.Uncommon
                    : PotionRarity.Common;
            } while (rigged && rarity == PotionRarity.Common);

            var bucket = pool.Where(p => p.Rarity == rarity).ToList();
            if (bucket.Count == 0)
                bucket = pool;

            PotionModel picked = rng.NextItem(bucket)!;
            pool.Remove(picked);
            options.Add(picked.ToMutable());
        }

        return options;
    }

    private static async Task<PotionModel?> ChooseOption(
        PlayerChoiceContext context,
        Player player,
        List<PotionModel> options)
    {
        UndoEndTurnIfNecessary(player);

        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(player);
        await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.None);

        try
        {
            int index;
            if (SiphonCmd.IsLocalChooser(player))
            {
                NPlayerHand.Instance?.CancelAllCardPlay();
                index = await PotionChoiceScreen.Show(options, new LocString("card_selection", "CHOOSE_POTION_HEADER")) ?? 0;
                synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndex(index));
            }
            else
            {
                index = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndex();
            }

            if (index < 0 || index >= options.Count)
            {
                Log.Warn($"Potion reroll choice index {index} out of range ({options.Count} options)");
                return null;
            }

            return options[index];
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }
    }

    // --- Picking the potion to reroll ---

    private static async Task<PotionModel?> SelectPotion(PlayerChoiceContext context, Player player)
    {
        List<PotionModel> candidates = player.Potions.ToList();

        if (candidates.Count == 0)
            return null;

        if (candidates.Count == 1)
        {
            FlashAutoChosen(candidates[0]);
            return candidates[0];
        }

        bool isLocalChooser = SiphonCmd.IsLocalChooser(player);
        if (isLocalChooser)
            NPlayerHand.Instance?.CancelAllCardPlay();

        UndoEndTurnIfNecessary(player);

        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(player);
        await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.CancelPlayCardActions);

        try
        {
            int index;
            if (isLocalChooser)
            {
                index = await WaitForLocalPotionClick(candidates);
                synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndex(index));
            }
            else
            {
                index = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndex();
            }

            if (index < 0 || index >= candidates.Count)
            {
                Log.Warn($"Potion reroll slot index {index} out of range ({candidates.Count} candidates)");
                return null;
            }

            return candidates[index];
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }
    }

    /// <summary> Same as CardSelectCmd.UndoEndTurnIfNecessary (private in the base game). </summary>
    private static void UndoEndTurnIfNecessary(Player player)
    {
        if (CombatManager.Instance.IsPlayerReadyToEndTurn(player) &&
            player.Creature.CombatState != null &&
            player.Creature.CombatState.CurrentSide == CombatSide.Player)
            CombatManager.Instance.TryUndoReadyToEndTurn(player);
    }

    private static IReadOnlyList<NPotionHolder> Holders =>
        NRun.Instance?.GlobalUi?.TopBar?.PotionContainer?.Holders ?? [];

    private static NPotionHolder? FindHolder(PotionModel potion) =>
        Holders.FirstOrDefault(h => GodotObject.IsInstanceValid(h) && h.Potion?.Model == potion);

    private static void FlashAutoChosen(PotionModel potion)
    {
        NPotionHolder? holder = FindHolder(potion);
        if (holder?.Potion is not { } nPotion || !holder.IsInsideTree())
            return;

        var glow = new OutlineGlow(holder, nPotion.Outline, tintSource: true);
        glow.Start(OutlineGlow.HoverColor);
        holder.GetTree().CreateTimer(SiphonTiming.AutoPickGlowSeconds).Timeout += glow.Stop;
    }

    /// <summary> Candidate holders while a local potion pick is open (holder → candidate index). </summary>
    private static Dictionary<NPotionHolder, int>? _pickHolders;
    private static TaskCompletionSource<int>? _pickSelection;

    /// <summary>
    /// While a local potion pick is open, the holder that default focus should land on: the focused candidate, or the
    /// first one. Tucking the played card away makes the game refocus its default control (the hand) a moment later.
    /// </summary>
    public static Control? PickFocusedControl
    {
        get
        {
            if (_pickHolders == null)
                return null;
            var valid = _pickHolders.Keys.Where(GodotObject.IsInstanceValid).ToList();
            return valid.FirstOrDefault(h => h.HasFocus()) ?? valid.FirstOrDefault();
        }
    }

    /// <summary> True for the whole local reroll: potion holders show tips but never open the use/discard popup. </summary>
    public static bool IsPicking => _pickHolders != null || _localRerolls > 0;

    /// <summary>
    /// Called by PotionRerollPickPatch when a potion holder is clicked (or confirmed with keyboard/controller).
    /// Returns true while a reroll is in progress, so the potion popup doesn't open.
    /// </summary>
    public static bool HandleHolderRelease(NPotionHolder holder)
    {
        if (!IsPicking)
            return false;

        if (_pickHolders != null && _pickHolders.TryGetValue(holder, out int index))
            _pickSelection?.TrySetResult(index);
        return true;
    }

    private static async Task<int> WaitForLocalPotionClick(List<PotionModel> candidates)
    {
        var holders = new Dictionary<NPotionHolder, int>();
        var glows = new List<OutlineGlow>();
        var callbacks = new List<(NPotionHolder Holder, StringName Signal, Callable Callable)>();

        for (int i = 0; i < candidates.Count; i++)
        {
            NPotionHolder? holder = FindHolder(candidates[i]);
            if (holder?.Potion is not { } nPotion)
                continue;

            holders[holder] = i;
            var glow = new OutlineGlow(holder, nPotion.Outline, tintSource: true);
            glow.Start(OutlineGlow.IdleColor);
            glows.Add(glow);

            var onFocus = Callable.From<NClickableControl>(_ => glow.FadeTo(OutlineGlow.HoverColor));
            var onUnfocus = Callable.From<NClickableControl>(_ => glow.FadeTo(OutlineGlow.IdleColor));
            holder.Connect(NClickableControl.SignalName.Focused, onFocus);
            holder.Connect(NClickableControl.SignalName.Unfocused, onUnfocus);
            callbacks.Add((holder, NClickableControl.SignalName.Focused, onFocus));
            callbacks.Add((holder, NClickableControl.SignalName.Unfocused, onUnfocus));
        }

        if (holders.Count == 0)
        {
            Log.Warn("Potion reroll: no potion holder nodes found, auto-selecting the first potion");
            return 0;
        }

        _pickSelection = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pickHolders = holders;

        try
        {
            SiphonCmd.ShowPrompt(new LocString("card_selection", "TO_REROLL_POTION"));
            SiphonCmd.TuckPlayedCardsAway();
            SiphonCmd.LockHandInput();
            StartControllerPick(holders.Keys.ToList());
            return await _pickSelection.Task;
        }
        finally
        {
            bool hadFocus = holders.Keys.Any(h => GodotObject.IsInstanceValid(h) && h.HasFocus());
            _pickHolders = null;
            _pickSelection = null;

            foreach (var (holder, signal, callable) in callbacks)
            {
                if (GodotObject.IsInstanceValid(holder) && holder.IsConnected(signal, callable))
                    holder.Disconnect(signal, callable);
            }
            foreach (var glow in glows)
                glow.Stop();

            SiphonCmd.HidePrompt();
            NCombatRoom.Instance?.EnableControllerNavigation();
            if (hadFocus)
                ActiveScreenContext.Instance.FocusOnDefaultControl();
        }
    }

    /// <summary>
    /// Keyboard/controller: everything stays navigable (hand, creatures, orbs) so the player can read it all; only
    /// the potions act on Space/A. Focus starts on the first potion; the potion shortcut toggles back to combat.
    /// </summary>
    private static void StartControllerPick(List<NPotionHolder> holders)
    {
        NCombatRoom.Instance?.EnableControllerNavigation();
        if (NControllerManager.Instance?.IsUsingDirectionalNavigation == true)
            holders.FirstOrDefault()?.TryGrabFocus();
    }
}
