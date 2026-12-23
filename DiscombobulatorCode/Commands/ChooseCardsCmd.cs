using System.Runtime.CompilerServices;
using Discombobulator.DiscombobulatorCode.Patches;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace Discombobulator.DiscombobulatorCode.Commands;

/// <summary>
/// The base game's choose-a-card screen, but for picking several of the cards at once: clicking a card toggles its
/// highlight, and the choice is made as soon as enough cards are highlighted.
/// </summary>
public static class ChooseCardsCmd
{
    /// <summary> The state of an open screen that takes several picks. </summary>
    private sealed class MultiPick(int picks)
    {
        public readonly int Picks = picks;
        public readonly List<CardModel> Selected = [];
    }

    /// <summary> Screens opened by this command. Any other choose-a-card screen keeps the base game's behaviour. </summary>
    private static readonly ConditionalWeakTable<NChooseACardSelectionScreen, MultiPick> MultiPicks = new();

    /// <summary>
    /// Lets <paramref name="player"/> choose <paramref name="picks"/> different cards of <paramref name="cards"/> (at
    /// most 3), in the order they were picked. With <paramref name="canSkip"/>, skipping takes only the cards
    /// highlighted so far, if any.
    /// </summary>
    public static async Task<List<CardModel>> FromChooseACardScreen(
        PlayerChoiceContext context, IReadOnlyList<CardModel> cards, Player player, int picks, bool canSkip = false)
    {
        picks = Math.Min(picks, cards.Count);
        if (picks <= 0)
            return [];
        if (picks == 1)
            return await CardSelectCmd.FromChooseACardScreen(context, cards, player, canSkip) is { } card ? [card] : [];

        // From here on, same as CardSelectCmd.FromChooseACardScreen but syncing a list of indexes.
        if (cards.Count > 3)
            throw new ArgumentException("Only works with 3 cards or fewer", nameof(cards));

        CardSelectCmd.UndoEndTurnIfNecessary(player);

        int minPicks = canSkip ? 0 : picks;
        List<CardModel> result;
        if (RunManager.Instance.CardSelectorStack.GetSelector(player) is { } selector)
        {
            result = (await selector.GetSelectedCards(cards, minPicks, picks)).ToList();
        }
        else
        {
            var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
            uint choiceId = synchronizer.ReserveChoiceId(player);
            await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.None);
            try
            {
                if (!SiphonCmd.IsLocalChooser(player))
                {
                    var indexes = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndexes() ?? [];
                    result = indexes.Select(i => cards[i]).ToList();
                }
                else if (RunManager.Instance.CardSelectorStack.LocalSelector is { } localSelector)
                {
                    result = (await localSelector.GetSelectedCards(cards, minPicks, picks)).ToList();
                }
                else
                {
                    NPlayerHand.Instance?.CancelAllCardPlay();
                    var screen = ShowScreen(cards, picks, canSkip);
                    foreach (var card in cards)
                        SaveManager.Instance.MarkCardAsSeen(card);
                    result = (await screen.CardsSelected()).ToList();
                    var indexes = result.Select(c => cards.IndexOf(c)).ToList();
                    synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndexes(indexes));
                }
            }
            finally
            {
                await context.SignalPlayerChoiceEnded();
            }
        }

        CardSelectCmd.LogChoice(player, result);
        return result;
    }

    private static NChooseACardSelectionScreen ShowScreen(IReadOnlyList<CardModel> cards, int picks, bool canSkip)
    {
        var screen = NChooseACardSelectionScreen.ShowScreen(cards, canSkip)!;
        MultiPicks.Add(screen, new MultiPick(picks));

        var header = new LocString("card_selection", "CHOOSE_CARDS_HEADER");
        header.Add("Amount", picks);
        screen._banner.label.SetTextAutoSize(header.GetFormattedText());

        // The rarity glows look like the selection highlight, so leave the glowing to the picked cards.
        foreach (var holder in screen._cardRow.GetChildren().OfType<NGridCardHolder>())
        {
            if (holder.CardNode is not { } node)
                continue;
            node.KillRarityGlow();
            node.CardHighlight.Modulate = NCardHighlight.playableColor;
        }
        return screen;
    }

    /// <summary>
    /// Toggles a clicked card. Returns false if the screen isn't one of this command's, so the click is the base game's.
    /// See <see cref="ChooseCardsTogglePatch"/>.
    /// </summary>
    internal static bool TryToggle(NChooseACardSelectionScreen screen, NCardHolder holder)
    {
        if (!MultiPicks.TryGetValue(screen, out var pick))
            return false;
        // Ignore clicks right after opening, like the base game, and any after the choice is made.
        if (Godot.Time.GetTicksMsec() - screen._openedTicks <= NChooseACardSelectionScreen._noSelectionTimeMsec
            || screen._completionSource.Task.IsCompleted
            || holder.CardModel is not { } card)
            return true;

        if (pick.Selected.Remove(card))
        {
            holder.CardNode?.CardHighlight.AnimHide();
            return true;
        }

        pick.Selected.Add(card);
        holder.CardNode?.CardHighlight.AnimShow();
        if (pick.Selected.Count >= pick.Picks)
        {
            screen._cardSelected = true;
            Complete(screen, pick);
        }
        return true;
    }

    /// <summary> Skips with the cards highlighted so far. Returns false if the screen isn't one of this command's. </summary>
    internal static bool TrySkip(NChooseACardSelectionScreen screen)
    {
        if (!MultiPicks.TryGetValue(screen, out var pick))
            return false;
        Complete(screen, pick);
        return true;
    }

    private static void Complete(NChooseACardSelectionScreen screen, MultiPick pick)
    {
        screen._screenComplete = true;
        screen._completionSource.TrySetResult(pick.Selected.ToList());
    }
}
