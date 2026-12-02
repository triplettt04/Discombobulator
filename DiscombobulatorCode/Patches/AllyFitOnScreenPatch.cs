using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Multiplayer fix: NCombatRoom.PositionPlayersAndPets lines players up leftwards from the centre, and
/// AdjustCreatureScaleForAspectRatio only shrinks the scene when a creature runs off the <em>right</em> edge.
/// With a zoomed-in camera, a camera offset or wide characters (the Discombobulator's bounds are ~360 wide vs ~240
/// for base characters), the furthest-left ally can end up partly or fully off screen. Shrink the scene, the same
/// way the base game does for the right edge, until every ally fits. Changes nothing when they already fit.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio")]
public static class AllyFitOnScreenPatch
{
    private const float ScreenMargin = 40f;

    [HarmonyPostfix]
    public static void Postfix(NCombatRoom __instance)
    {
        Control allies = __instance._allyContainer;
        Control enemies = __instance._enemyContainer;
        if (allies == null || !GodotObject.IsInstanceValid(allies))
            return;

        float left = float.MaxValue;
        foreach (var node in __instance._creatureNodes)
        {
            if (!GodotObject.IsInstanceValid(node) || node.Entity.Side != CombatSide.Player ||
                node.Visuals?.Bounds is not { } bounds || !GodotObject.IsInstanceValid(bounds))
                continue;
            left = Mathf.Min(left, bounds.GetGlobalRect().Position.X);
        }
        if (left == float.MaxValue)
            return;

        float roomLeft = __instance.GetGlobalRect().Position.X + ScreenMargin;
        if (left >= roomLeft)
            return;

        // Scaling a container about its origin (the room centre) pulls everything in it towards the centre.
        float centre = allies.GetGlobalTransform().Origin.X;
        if (centre - left <= 0f)
            return;
        float k = Mathf.Clamp((centre - roomLeft) / (centre - left), 0.5f, 1f);

        allies.Scale *= k;
        if (enemies != null && GodotObject.IsInstanceValid(enemies))
            enemies.Scale *= k;
    }
}