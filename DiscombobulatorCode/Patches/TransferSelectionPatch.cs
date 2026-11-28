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

/// <summary> Turns the hand's upgrade-select preview into a transfer preview while a <see cref="TransferSelection"/> is active. </summary>
[HarmonyPatch]
public static class TransferSelectionPatch
{
    private static TransferSelection? ActiveFor(NPlayerHand hand) =>
        hand.CurrentMode == NPlayerHand.Mode.UpgradeSelect ? TransferSelection.Current : null;

    private static bool IsFromTo(NPlayerHand hand) => ActiveFor(hand)?.Kind == TransferSelectionKind.FromTo;

    private static NPlayerHand? Hand => NCombatRoom.Instance?.Ui?.Hand;
    
    private static readonly List<CardModel> PendingReceivers = [];
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.SelectCards))]
    public static void SelectCards(ref NPlayerHand.Mode __3)
    {
        if (TransferSelection.Current != null)
            __3 = NPlayerHand.Mode.UpgradeSelect;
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
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.DeselectCard))]
    public static void DeselectCard(NPlayerHand __instance)
    {
        if (IsFromTo(__instance))
            RefreshPreview(__instance);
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
        if (Hand is not { } hand || ActiveFor(hand) is not { } selection)
            return true;

        __instance.RemoveExistingCards();
        var card = __instance.Card;
        __instance._arrows.Visible = card != null;
        if (card == null)
            return false;

        if (selection.Kind == TransferSelectionKind.FromTo)
        {
            var giver = card;
            AddSlot(__instance, __instance._before, Preview(giver, p => selection.ApplyGiverPreview(p)), true, PileOf(giver));

            var receiver = hand._selectedCards.Count > 1 ? hand._selectedCards[1] : null;
            if (receiver != null)
                AddSlot(__instance, __instance._after,
                    Preview(receiver, p => selection.ApplyReceiverPreview(p, giver)), true, PileOf(receiver));
            return false;
        }

        // One card: the real card on the left, its value after the transfer on the right.
        AddSlot(__instance, __instance._before, card, true, PileOf(card));
        AddSlot(__instance, __instance._after, selection.Kind == TransferSelectionKind.From
            ? Preview(card, p => selection.ApplyGiverPreview(p))
            : Preview(card, p => selection.ApplyReceiverPreview(p, selection.Giver)), false, PileOf(card));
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
    
    private static NPreviewCardHolder? AddSlot(NUpgradePreview preview, Control slot, CardModel card, bool clickable,
        PileType pile)
    {
        var node = NCard.Create(card, ModelVisibility.Visible);
        if (node == null)
            return null;

        var holder = NPreviewCardHolder.Create(node, !clickable, clickable);
        if (holder == null)
            return null;

        slot.AddChildSafely(holder);
        holder.FocusMode = clickable ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
        if (clickable)
            holder.Connect(NCardHolder.SignalName.Pressed, Callable.From<NCardHolder>(preview.ReturnCard));
        holder.CardNode?.UpdateVisuals(pile, CardPreviewMode.Normal);
        return holder;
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