using System.Runtime.CompilerServices;
using Discombobulator.DiscombobulatorCode.Commands;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// The peek button sits left of the player, over the slotted relics. Peeking is how the player looks at the combat
/// behind a card-choice screen (e.g. which relic is glowing gold for the Siphon that opened it, and its tips), so
/// while peeking in combat the button moves to the top left, just under the top bar's relics, and moves back after.
/// <para>The card being played tucks to the button's CurrentCardMarker while peeking. Instead of following the
/// button, it goes where a Siphon pick tucks it (<see cref="SiphonCmd.TuckPosition"/>): beside the player, clear of
/// the slotted relics.</para>
/// </summary>
[HarmonyPatch(typeof(NPeekButton), nameof(NPeekButton.SetPeeking))]
public static class PeekButtonPlacementPatch
{
    private const float Margin = 16f;

    private sealed record Placement(Vector2 Position, Vector2 MarkerPosition);

    private static readonly ConditionalWeakTable<NPeekButton, Placement> Moved = new();

    // Before SetPeeking emits Toggled, which tucks the played cards to the marker.
    [HarmonyPrefix]
    public static void Prefix(NPeekButton __instance, bool isPeeking)
    {
        if (__instance.IsPeeking == isPeeking)
            return;

        if (isPeeking)
            MoveClearOfRelics(__instance);
        else
            Restore(__instance);
    }

    private static void MoveClearOfRelics(NPeekButton button)
    {
        if (!CombatManager.Instance.IsInProgress)
            return;
        var inventory = NRun.Instance?.GlobalUi?.RelicInventory;
        if (inventory == null || !GodotObject.IsInstanceValid(inventory))
            return;

        // Before moving: for the hand's own peek button, this reads its marker where it normally is.
        Vector2? tuck = SiphonCmd.TuckPosition();

        var marker = button.CurrentCardMarker;
        Moved.AddOrUpdate(button, new Placement(button.Position, marker.Position));
        button.GlobalPosition = new Vector2(inventory.GlobalPosition.X, RelicRowsBottom(inventory) + Margin);
        if (tuck is { } position)
            marker.GlobalPosition = position;
    }

    private static void Restore(NPeekButton button)
    {
        if (!Moved.TryGetValue(button, out var placement))
            return;
        Moved.Remove(button);
        if (!GodotObject.IsInstanceValid(button))
            return;

        button.Position = placement.Position;
        button.CurrentCardMarker.Position = placement.MarkerPosition;
    }

    /// <summary> The bottom of the top bar's relic rows (the inventory node itself is much taller than its relics). </summary>
    private static float RelicRowsBottom(Control inventory)
    {
        float bottom = inventory.GlobalPosition.Y;
        foreach (var child in inventory.GetChildren())
        {
            if (child is Control { Visible: true } relic)
                bottom = Mathf.Max(bottom, relic.GetGlobalRect().End.Y);
        }
        return bottom;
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
