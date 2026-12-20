using Discombobulator.DiscombobulatorCode.Nodes;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Keyboard/controller while peeking at the combat from a card-choice screen. The screen then hands focus to the
/// combat room, but the room has switched its focus off because the screen, not the room, is the active one, so
/// nothing can take focus ("This control can't grab focus"). While peeking, the room keeps its focus on, and focus
/// starts on the relic being Siphoned (its glow says what the screen is for, and focusing it shows its tips).
/// </summary>
public static class PeekFocusPatch
{
    /// <summary> Whether the top overlay screen is being peeked through, in combat. </summary>
    private static bool IsPeekingOverlay()
    {
        if (!CombatManager.Instance.IsInProgress || NOverlayStack.Instance?.Peek() is not Node screen)
            return false;
        return FindPeekButton(screen) is { IsPeeking: true };
    }

    private static NPeekButton? FindPeekButton(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is NPeekButton button)
                return button;
            if (FindPeekButton(child) is { } found)
                return found;
        }
        return null;
    }

    [HarmonyPatch(typeof(NCombatRoom), "OnActiveScreenUpdated")]
    public static class KeepCombatFocusable
    {
        [HarmonyPostfix]
        public static void Postfix(NCombatRoom __instance)
        {
            if (IsPeekingOverlay())
                __instance.SetFocusBehaviorRecursive(Control.FocusBehaviorRecursiveEnum.Inherited);
        }
    }

    [HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.DefaultFocusedControl), MethodType.Getter)]
    public static class StartOnSiphonedRelic
    {
        [HarmonyPostfix]
        public static void Postfix(NCombatRoom __instance, ref Control __result)
        {
            if (!IsPeekingOverlay())
                return;

            if (SlottedRelicHighlight.LocalSiphoningOrb() is { } orb)
            {
                __result = orb;
                return;
            }

            // The hand (the room's default) can't take focus while a Siphon locks it: start on a creature instead.
            if (!__instance.Ui.Hand.ActiveHolders.Any(h => h.FocusMode == Control.FocusModeEnum.All)
                && __instance.CreatureNodes.FirstOrDefault(c => c.IsInteractable
                    && c.Hitbox.FocusMode == Control.FocusModeEnum.All) is { } creature)
                __result = creature.Hitbox;
        }
    }
}
