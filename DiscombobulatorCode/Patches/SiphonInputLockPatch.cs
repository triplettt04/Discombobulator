using Discombobulator.DiscombobulatorCode.Commands;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// While a Siphon has input locked, treat it like a hand card selection: potions can't be used.
/// (The popup checks this when it opens, so its Use button comes up disabled.)
/// </summary>
[HarmonyPatch(typeof(NPotionPopup), "InACardSelectScreen", MethodType.Getter)]
public static class SiphonPotionLockPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref bool __result)
    {
        __result |= SiphonCmd.IsLockingInput;
    }
}

/// <summary>
/// Discarding a potion during a Siphon would normally queue behind the card/potion doing the Siphon. Hold it instead
/// and apply it with the next relic pick, before the picked relic resolves (see <see cref="SiphonCmd.TryDeferDiscard"/>).
/// </summary>
[HarmonyPatch(typeof(NPotionPopup), nameof(NPotionPopup.OnDiscardButtonPressed))]
public static class SiphonPotionDiscardPatch
{
    [HarmonyPrefix]
    public static bool Prefix(NPotionPopup __instance)
    {
        NPotionHolder holder = __instance._holder;
        if (holder?.Potion?.Model is not { } potion || !SiphonCmd.TryDeferDiscard(potion))
            return true;

        // Same as the base game: grey the potion out until it's actually removed.
        holder.DisableUntilPotionRemoved();
        return false;
    }
}

/// <summary>
/// A siphoned relic's effect can open a real hand selection while the Siphon lock is still on.
/// Raise and un-dim the hand for it, then dim it again once the pick is made if the Siphon is still running.
/// </summary>
[HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.SelectCards))]
public static class SiphonHandSelectionPatch
{
    [HarmonyPostfix]
    public static void Postfix(NPlayerHand __instance, ref Task<IEnumerable<CardModel>> __result)
    {
        if (!SiphonCmd.IsLockingInput)
            return;

        SiphonCmd.DimHandCards(__instance, false);
        __result = RedimAfter(__instance, __result);
    }

    private static async Task<IEnumerable<CardModel>> RedimAfter(NPlayerHand hand, Task<IEnumerable<CardModel>> selection)
    {
        var picked = await selection;
        SiphonCmd.ReapplyHandLock(hand);
        return picked;
    }
}

/// <summary>
/// Hand cards glow whenever CanPlay() is true, which it still is during a Siphon. Hide the glow while the Siphon
/// lock is on (cards generated mid-Siphon included), unless a real hand selection is open inside the Siphon.
/// </summary>
[HarmonyPatch(typeof(NHandCardHolder), nameof(NHandCardHolder.UpdateCard))]
public static class SiphonHandGlowPatch
{
    [HarmonyPostfix]
    public static void Postfix(NHandCardHolder __instance)
    {
        if (!SiphonCmd.IsLockingInput || __instance.CardNode == null || !__instance.IsNodeReady())
            return;
        if (NPlayerHand.Instance is { IsInCardSelection: true })
            return;

        __instance.CardNode.CardHighlight.AnimHide();
    }
}

/// <summary>
/// The base game only greys out End Turn for real card selections; do the same while a Siphon has input locked.
/// </summary>
[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton.RefreshEnabled))]
public static class SiphonEndTurnLockPatch
{
    [HarmonyPostfix]
    public static void Postfix(NEndTurnButton __instance)
    {
        if (SiphonCmd.IsLockingInput)
            __instance.Disable();
    }
}

[HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.DisableControllerNavigation))]
public static class SiphonHandFocusPatch
{
    [HarmonyPrefix]
    public static bool Prefix() => !SiphonCmd.IsLockingInput;
}

/// <summary>
/// While a local relic or potion pick is open, keyboard/controller focus belongs on what can be picked, not the (locked) hand,
/// if anything asks the combat room for its default focus mid-pick.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.DefaultFocusedControl), MethodType.Getter)]
public static class SiphonPickFocusPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref Control __result)
    {
        if ((SiphonCmd.PickFocusedControl ?? PotionRerollCmd.PickFocusedControl) is { } pick)
            __result = pick;
    }
}
