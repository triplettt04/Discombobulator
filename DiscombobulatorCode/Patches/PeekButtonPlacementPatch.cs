using System.Runtime.CompilerServices;
using Discombobulator.DiscombobulatorCode.Commands;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// The peek button normally sits left of the player, over the slotted relics. Peeking is how the player looks at the
/// combat behind a card-choice screen (e.g. which relic is glowing gold for the Siphon that opened it, and its tips),
/// so in combat the button goes to the top left instead, just under the top bar's relics (and, in
/// multiplayer, the player list below them, which would otherwise take its clicks). It's placed when it's shown
/// rather than when it's pressed, so it stays under the mouse while toggling back and forth.
/// </summary>
[HarmonyPatch(typeof(NPeekButton))]
public static class PeekButtonPlacementPatch
{
    private const float Margin = 16f;

    // Buttons start enabled, so a screen opened in combat never gets an OnEnable for its first showing.
    [HarmonyPatch(nameof(NPeekButton._Ready))]
    [HarmonyPostfix]
    public static void ReadyPostfix(NPeekButton __instance) => MoveClearOfRelics(__instance);

    // The hand's button is reused for every selection, so the relic rows may have changed since the last one.
    [HarmonyPatch("OnEnable")]
    [HarmonyPostfix]
    public static void OnEnablePostfix(NPeekButton __instance) => MoveClearOfRelics(__instance);

    private static void MoveClearOfRelics(NPeekButton button)
    {
        if (!CombatManager.Instance.IsInProgress || button.IsPeeking)
            return;
        var globalUi = NRun.Instance?.GlobalUi;
        var inventory = globalUi?.RelicInventory;
        if (inventory == null || !GodotObject.IsInstanceValid(inventory))
            return;

        var target = new Vector2(inventory.GlobalPosition.X, TopLeftUiBottom(inventory, globalUi!.MultiplayerPlayerContainer) + Margin);
        // The hand may still be sliding up from its disabled position; aim for where the button will come to rest.
        if (button.GetParent() is NPlayerHand hand)
            target += hand.Position - NPlayerHand._showPosition;

        Vector2 before = button.Position;
        button.GlobalPosition = target;
        // The marker stays where the base game has it: SiphonCmd.TuckPosition starts from the hand's marker.
        button.CurrentCardMarker.Position += before - button.Position;
    }

    /// <summary>
    /// The bottom of the relic rows, or of the multiplayer player list, which hangs from them. Both are measured from
    /// where they normally are, since they slide off-screen while some other screens are open.
    /// </summary>
    private static float TopLeftUiBottom(NRelicInventory inventory, Control? playerList)
    {
        float relicsBottom = inventory.GetDefaultPosition().Y + ChildrenBottom(inventory);
        // The list is empty in singleplayer.
        if (playerList == null || !GodotObject.IsInstanceValid(playerList) || playerList.GetChildCount() == 0)
            return relicsBottom;
        return Mathf.Max(relicsBottom, inventory.GetBottomOfInventory().Y + ChildrenBottom(playerList));
    }

    /// <summary> How far down a container's children reach (the container itself is much taller than them). </summary>
    private static float ChildrenBottom(Control container)
    {
        float bottom = 0f;
        foreach (var node in container.GetChildren())
        {
            if (node is Control { Visible: true } child)
                bottom = Mathf.Max(bottom, child.Position.Y + child.Size.Y);
        }
        return bottom;
    }
}

/// <summary>
/// The card being played tucks to the peek button's CurrentCardMarker while peeking. Send it where a Siphon pick tucks
/// it (<see cref="SiphonCmd.TuckPosition"/>) instead: beside the player, clear of the slotted relics.
/// </summary>
[HarmonyPatch(typeof(NPeekButton), nameof(NPeekButton.SetPeeking))]
public static class PeekTuckPositionPatch
{
    private sealed record MarkerPosition(Vector2 Value);

    private static readonly ConditionalWeakTable<NPeekButton, MarkerPosition> Moved = new();

    // Before SetPeeking emits Toggled, which tucks the played cards to the marker.
    [HarmonyPrefix]
    public static void Prefix(NPeekButton __instance, bool isPeeking)
    {
        if (__instance.IsPeeking == isPeeking)
            return;

        var marker = __instance.CurrentCardMarker;
        if (isPeeking)
        {
            if (!CombatManager.Instance.IsInProgress || SiphonCmd.TuckPosition() is not { } tuck)
                return;
            Moved.AddOrUpdate(__instance, new MarkerPosition(marker.Position));
            marker.GlobalPosition = tuck;
        }
        else if (Moved.TryGetValue(__instance, out var original))
        {
            Moved.Remove(__instance);
            marker.Position = original.Value;
        }
    }
}

/// <summary>
/// A Siphon pick has already tucked the played cards beside the player (<see cref="SiphonCmd.TuckPlayedCardsAway"/>).
/// Peeking from a selection that the Siphon opened would tuck them again, halving them once more; leave them as they
/// are instead. Un-peeking tweens them back to where they were, so they don't move then either.
/// </summary>
[HarmonyPatch(typeof(NCombatUi), nameof(NCombatUi.OnPeekButtonToggled))]
public static class PeekKeepsTuckedCardsPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCombatUi __instance, NPeekButton peekButton)
    {
        // SiphonCmd's own tuck runs through here too, but marks the cards tucked only after it.
        if (!peekButton.IsPeeking || !SiphonCmd.PlayedCardsTucked)
            return;

        __instance._playContainerPeekModeTween?.Kill();
        __instance._playContainerPeekModeTween = null;
        foreach (var card in __instance.PlayContainerCards)
        {
            if (!GodotObject.IsInstanceValid(card))
                continue;
            if (__instance._originalPlayContainerCardPositions.TryGetValue(card, out var position))
                card.Position = position;
            if (__instance._originalPlayContainerCardScales.TryGetValue(card, out var scale))
                card.Scale = scale;
        }
    }
}
