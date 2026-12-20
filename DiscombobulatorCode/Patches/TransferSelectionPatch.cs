using System.Globalization;
using System.Runtime.CompilerServices;
using Discombobulator.DiscombobulatorCode.Commands;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TextEffects;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Previews a transfer while a <see cref="TransferSelection"/> is active. Picking two cards turns the hand's
/// upgrade-select preview into a from/to preview; picking one shows the values on the selected card itself.
/// </summary>
[HarmonyPatch]
public static class TransferSelectionPatch
{
    private static TransferSelection? ActiveFor(NPlayerHand hand) =>
        TransferSelection.Current is { } selection && hand.CurrentMode == selection.HandMode ? selection : null;

    private static bool IsFromTo(NPlayerHand hand) => ActiveFor(hand)?.Kind == TransferSelectionKind.FromTo;

    private static NPlayerHand? Hand => NCombatRoom.Instance?.Ui?.Hand;
    
    private static readonly List<CardModel> PendingReceivers = [];
    
    /// <summary> Redraws a single picked card once it's in the selected container, so it shows its preview values. </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.SelectCardInSimpleMode))]
    public static void SelectCardInSimpleMode(NPlayerHand __instance)
    {
        if (ActiveFor(__instance) != null && __instance._selectedCards.LastOrDefault() is { } card)
            __instance.GetCard(card)?.UpdateVisuals(PileOf(card), CardPreviewMode.Normal);
    }

    /// <summary>
    /// Draws a single picked card from a preview copy with the transfer applied. The node keeps its real model (the
    /// hand finds cards by it), so the copy is only swapped in while drawing. Once the card is deselected or the
    /// selection ends, the next redraw shows its real values.
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
    public static void UpdateVisualsPrefix(NCard __instance, out CardModel? __state)
    {
        __state = null;
        if (TransferSelection.Current == null || __instance._model is not { } card || Hand is not { } hand ||
            ActiveFor(hand) is not { } selection)
            return;

        CardModel preview;
        switch (__instance.GetParent())
        {
            case NSelectedHandCardHolder when hand._selectedCards.Contains(card):
                preview = Preview(card, selection.ApplySinglePreview);
                break;
            // Distribution: a card left in Hand shows the share it would get
            case NHandCardHolder when !hand._selectedCards.Contains(card) &&
                                      card != selection.SpreadGiver(hand._selectedCards) &&
                                      selection.SpreadAdded(hand._selectedCards) is { } added:
                preview = Preview(card, p => selection.ApplySpreadPreview(p, added));
                break;
            default:
                return;
        }

        __state = card;
        __instance._model = preview;
    }

    /// <summary> Redraws the cards left in Hand, so Distribution's share follows the giver being picked or put back. </summary>
    private static void RefreshHandSpread(NPlayerHand hand)
    {
        if (TransferSelection.Current == null || TransferCmd.DistributionAmount(TransferSelection.Current.Player) <= 0)
            return;
        foreach (var holder in hand.ActiveHolders)
            holder.UpdateCard();
    }

    // A finalizer, so the real model is restored after the postfixes (which draw the card's markers) and on errors.
    [HarmonyFinalizer]
    [HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
    public static void UpdateVisualsFinalizer(NCard __instance, CardModel? __state)
    {
        if (__state != null)
            __instance._model = __state;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.SelectCardInUpgradeMode))]
    public static bool SelectCardInUpgradeMode(NPlayerHand __instance, NHandCardHolder __0)
    {
        if (!IsFromTo(__instance))
            return true;

        var selected = __instance._selectedCards;
        if (selected.Count >= 2)
            ReturnToHand(__instance, selected[1], __instance._upgradePreview._after.GlobalPosition);

        if(__0.CardNode?.Model != null)
            selected.Add(__0.CardNode.Model);
        
        RefreshPreview(__instance);
        __instance.RemoveCardHolder(__0);
        __instance.RefreshSelectModeConfirmButton();
        RefreshHandSpread(__instance);
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.DeselectCard))]
    public static void DeselectCard(NPlayerHand __instance)
    {
        if (!IsFromTo(__instance))
            return;
        RefreshPreview(__instance);
        RefreshHandSpread(__instance);
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NUpgradePreview), nameof(NUpgradePreview.ReturnCard))]
    public static bool ReturnCard(NUpgradePreview __instance, NCardHolder __0)
    {
        if (Hand is not { } hand || !IsFromTo(hand))
            return true;

        __0.Pressed -= __instance.ReturnCard;
        int slot = __0.GetParent() == __instance._before ? 0 : 1;
        if (slot < hand._selectedCards.Count)
            ReturnToHand(hand, hand._selectedCards[slot], __0.GlobalPosition);
        return false;
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.AfterCardsSelected))]
    public static void AfterCardsSelected(NPlayerHand __instance)
    {
        if (IsFromTo(__instance))
            PendingReceivers.AddRange(__instance._selectedCards.Skip(1));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.OnSelectModeSourceFinished))]
    public static void OnSelectModeSourceFinished(NPlayerHand __instance)
    {
        if (PendingReceivers.Count == 0)
            return;

        var receivers = PendingReceivers.ToList();
        PendingReceivers.Clear();
        foreach (var card in receivers)
        {
            // Skip it if it has left the hand meanwhile or already has a card node there.
            if (card.Pile?.Type != PileType.Hand || __instance.GetCardHolder(card) != null)
                continue;
            if (NCard.Create(card, ModelVisibility.Visible) is { } node)
                __instance.Add(node, -1);
        }
    }

    private static void ReturnToHand(NPlayerHand hand, CardModel card, Vector2 from)
    {
        var node = NCard.Create(card, ModelVisibility.Visible);
        if (node == null)
            return;
        node.GlobalPosition = from;
        hand.DeselectCard(node);
    }

    private static void RefreshPreview(NPlayerHand hand)
    {
        var selected = hand._selectedCards;
        hand._upgradePreview.Card = selected.FirstOrDefault();
        hand._upgradePreviewContainer.Visible = selected.Count > 0;
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NUpgradePreview), nameof(NUpgradePreview.Reload))]
    public static bool Reload(NUpgradePreview __instance)
    {
        if (Hand is not { } hand || ActiveFor(hand) is not { Kind: TransferSelectionKind.FromTo } selection)
            return true;

        __instance.RemoveExistingCards();
        var card = __instance.Card;
        __instance._arrows.Visible = card != null;
        if (card == null)
            return false;

        AddSlot(__instance, __instance._before, Preview(card, selection.ApplyGiverPreview), PileOf(card));

        if (hand._selectedCards.Count > 1)
        {
            var receiver = hand._selectedCards[1];
            AddSlot(__instance, __instance._after,
                Preview(receiver, p => selection.ApplyReceiverPreview(p, card)), PileOf(receiver));
        }
        return false;
    }

    private static CardModel Preview(CardModel card, Action<CardModel> apply)
    {
        var preview = card.CardScope == null ? card.CreateClone() : card.CardScope.CloneCard(card);
        apply(preview);
        preview.UpgradePreviewType = card.Pile?.IsCombatPile == true
            ? CardUpgradePreviewType.Combat
            : CardUpgradePreviewType.Deck;
        return preview;
    }
    
    private static PileType PileOf(CardModel card) => card.Pile?.Type ?? PileType.None;
    
    private static void AddSlot(NUpgradePreview preview, Control slot, CardModel card, PileType pile)
    {
        var node = NCard.Create(card, ModelVisibility.Visible);
        if (node == null)
            return;

        var holder = NPreviewCardHolder.Create(node, showHoverTips: false, scaleOnHover: true);
        if (holder == null)
            return;

        slot.AddChildSafely(holder);
        holder.FocusMode = Control.FocusModeEnum.All;
        holder.Connect(NCardHolder.SignalName.Pressed, Callable.From<NCardHolder>(preview.ReturnCard));
        holder.CardNode?.UpdateVisuals(pile, CardPreviewMode.Normal);
    }
}

[HarmonyPatch(typeof(DynamicVar), nameof(DynamicVar.ToHighlightedString))]
public static class TransferPreviewHighlight
{
    private static readonly ConditionalWeakTable<DynamicVar, object> Decreased = new();
    private static readonly object Marker = new();

    public static void MarkDecreased(DynamicVar value) => Decreased.AddOrUpdate(value, Marker);

    [HarmonyPostfix]
    public static void Postfix(DynamicVar __instance, ref string __result)
    {
        if (Decreased.TryGetValue(__instance, out _))
            __result = StsTextUtilities.HighlightChangeText(
                __instance.ShownValue.ToString(CultureInfo.InvariantCulture), -1);
    }
}