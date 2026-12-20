using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Corrects the multiplayer combat layout after the base game has placed everyone. It measures where creatures and
/// orbs actually ended up and moves or shrinks only the ally/enemy <em>containers</em>; it never re-implements
/// NCombatRoom.PositionPlayersAndPets. Each step does nothing when the layout is already fine, so base-game layout
/// changes make these corrections stop applying rather than fight the new layout.
/// <list type="number">
/// <item>Centring: with FullyCenterPlayers (e.g. Kaiser Crab), the base game centres only the local player and lines
/// the other players up to its left. Centre the whole group instead.</item>
/// <item>Left-edge fit: the base game only shrinks the scene when a creature runs off the <em>right</em> edge. Wide
/// characters (the Discombobulator's bounds are ~360 wide vs ~240) can push the furthest-left ally off screen.</item>
/// <item>Orb clearance: the local player's orb arc extends past its bounds towards the enemies, and enemy hitboxes
/// (drawn after the allies) take the mouse over any orb they overlap. Slide the allies until the orbs are clear.</item>
/// </list>
/// AdjustCreatureScaleForAspectRatio runs on room creation and window resize; <see cref="Relayout"/> also runs it
/// when the local orb layout settles, since orbs animate into place and their count can change mid-combat.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio")]
public static class AllyLayoutPatch
{
    private const float ScreenMargin = 40f;
    private const float OrbMargin = 12f;
    private const int MaxClearancePasses = 4;
    private const string BasePositionMeta = "discombobulator_ally_base_position";

    /// <summary> Undo our previous shift so the base method measures (and we correct) the original layout. </summary>
    [HarmonyPrefix]
    public static void Prefix(NCombatRoom __instance)
    {
        Control allies = __instance._allyContainer;
        if (allies == null || !GodotObject.IsInstanceValid(allies))
            return;
        if (allies.HasMeta(BasePositionMeta))
            allies.Position = allies.GetMeta(BasePositionMeta).AsVector2();
        else
            allies.SetMeta(BasePositionMeta, allies.Position);
    }

    [HarmonyPostfix]
    public static void Postfix(NCombatRoom __instance)
    {
        Control allies = __instance._allyContainer;
        if (allies == null || !GodotObject.IsInstanceValid(allies))
            return;

        if (__instance._visuals?.Encounter?.FullyCenterPlayers == true)
            CentreAllies(__instance, allies);

        FitLeftEdge(__instance, allies);

        for (int i = 0; i < MaxClearancePasses; i++)
        {
            float shift = OrbClearanceShift(__instance);
            if (shift == 0f)
                break;
            ShiftAllies(allies, shift);
            FitLeftEdge(__instance, allies);
        }
    }

    /// <summary> Re-runs the room's layout (base + this patch). Safe to call at any time. </summary>
    public static void Relayout()
    {
        var room = NCombatRoom.Instance;
        if (room != null && GodotObject.IsInstanceValid(room) && room.IsInsideTree())
            room.AdjustCreatureScaleForAspectRatio();
    }

    // ---- Steps ----

    private static void CentreAllies(NCombatRoom room, Control allies)
    {
        var players = AllyNodes(room).Where(n => n.Entity.IsPlayer).ToList();
        if (players.Count < 2)
            return;
        Rect2? group = Union(AllyNodes(room).Select(BoundsRect));
        if (group is not { } rect)
            return;
        float shift = allies.GetGlobalTransform().Origin.X - rect.GetCenter().X;
        if (Mathf.Abs(shift) >= 1f)
            ShiftAllies(allies, shift);
    }

    private static void FitLeftEdge(NCombatRoom room, Control allies)
    {
        Control enemies = room._enemyContainer;
        float left = AllyNodes(room).Select(BoundsRect).Where(r => r.HasValue)
            .Select(r => r!.Value.Position.X).DefaultIfEmpty(float.MaxValue).Min();
        if (left == float.MaxValue)
            return;

        float roomLeft = room.GetGlobalRect().Position.X + ScreenMargin;
        if (left >= roomLeft)
            return;

        // Scaling a container about its origin pulls everything in it towards that origin.
        float centre = allies.GetGlobalTransform().Origin.X;
        if (centre - left <= 0f)
            return;
        float k = Mathf.Clamp((centre - roomLeft) / (centre - left), 0.5f, 1f);

        allies.Scale *= k;
        if (enemies != null && GodotObject.IsInstanceValid(enemies))
            enemies.Scale *= k;
    }

    /// <summary>
    /// Global X shift that moves the local orbs clear of every enemy hitbox, or 0 if they are already clear (or no
    /// shift helps). Tries the smaller of "left past the hitbox" and "right past the hitbox" first, and only accepts a
    /// shift that clears the orbs without pushing allies into more enemy hitboxes than before.
    /// </summary>
    private static float OrbClearanceShift(NCombatRoom room)
    {
        var orbs = LocalOrbRects(room);
        if (orbs.Count == 0)
            return 0f;
        var hitboxes = EnemyHitboxRects(room);
        if (hitboxes.Count == 0)
            return 0f;

        float left = 0f, right = 0f;
        foreach (var orb in orbs)
        foreach (var hit in hitboxes)
        {
            if (!orb.Intersects(hit))
                continue;
            left = Mathf.Max(left, orb.End.X - hit.Position.X);
            right = Mathf.Max(right, hit.End.X - orb.Position.X);
        }
        if (left == 0f && right == 0f)
            return 0f;

        var bodies = AllyNodes(room).Select(BoundsRect).Where(r => r.HasValue).Select(r => r!.Value).ToList();
        int bodyOverlaps = Overlaps(bodies, hitboxes, 0f);

        foreach (float shift in new[] { -left, right }.OrderBy(Mathf.Abs))
        {
            if (Overlaps(orbs, hitboxes, shift) == 0 && Overlaps(bodies, hitboxes, shift) <= bodyOverlaps)
                return shift;
        }
        return 0f;
    }

    // ---- Measuring ----

    private static IEnumerable<NCreature> AllyNodes(NCombatRoom room) =>
        room._creatureNodes.Where(n => GodotObject.IsInstanceValid(n) && n.Entity.Side == CombatSide.Player);

    private static Rect2? BoundsRect(NCreature node) =>
        node.Visuals?.Bounds is { } bounds && GodotObject.IsInstanceValid(bounds) ? bounds.GetGlobalRect() : null;

    private static List<Rect2> LocalOrbRects(NCombatRoom room)
    {
        NOrbManager? manager = room._creatureNodes
            .Where(GodotObject.IsInstanceValid)
            .Select(n => n.OrbManager)
            .FirstOrDefault(m => m != null && GodotObject.IsInstanceValid(m) && m.IsLocal);
        if (manager == null)
            return new List<Rect2>();

        // NOrb itself is zero-sized; its outline is the ring the orb/relic sits in.
        return manager._orbs
            .Where(o => GodotObject.IsInstanceValid(o) && o.IsVisibleInTree())
            .Select(o => o._outline is { } outline && GodotObject.IsInstanceValid(outline)
                ? outline.GetGlobalRect()
                : new Rect2(o.GlobalPosition - new Vector2(30, 30), new Vector2(60, 60)))
            .Select(r => r.Grow(OrbMargin))
            .ToList();
    }

    private static List<Rect2> EnemyHitboxRects(NCombatRoom room) =>
        room._creatureNodes
            .Where(n => GodotObject.IsInstanceValid(n) && n.Entity.Side != CombatSide.Player)
            .Select(n => n.Hitbox)
            .Where(h => h != null && GodotObject.IsInstanceValid(h) && h.IsVisibleInTree() &&
                        h.MouseFilter != Control.MouseFilterEnum.Ignore)
            .Select(h => h.GetGlobalRect())
            .Where(r => r.HasArea())
            .ToList();

    private static int Overlaps(List<Rect2> moving, List<Rect2> fixedRects, float shiftX)
    {
        var offset = new Vector2(shiftX, 0f);
        int count = 0;
        foreach (var m in moving)
        {
            var shifted = new Rect2(m.Position + offset, m.Size);
            count += fixedRects.Count(f => shifted.Intersects(f));
        }
        return count;
    }

    private static Rect2? Union(IEnumerable<Rect2?> rects)
    {
        Rect2? result = null;
        foreach (var r in rects)
        {
            if (r is not { } rect)
                continue;
            result = result is { } acc ? acc.Merge(rect) : rect;
        }
        return result;
    }

    // ---- Moving ----

    /// <summary> Moves the ally container by a global-space X distance. </summary>
    private static void ShiftAllies(Control allies, float globalShiftX)
    {
        // Position is in the parent's space: divide out the parent's (camera) scale.
        float parentScale = allies.GetGlobalTransform().Scale.X / Mathf.Max(allies.Scale.X, 0.0001f);
        if (Mathf.IsZeroApprox(parentScale))
            return;
        allies.Position += new Vector2(globalShiftX / parentScale, 0f);
    }
}

/// <summary>
/// Orbs tween into a new arc whenever the local orb count or capacity changes (e.g. a relic is slotted). Once the
/// tween finishes, re-run the combat layout so the orb-clearance check sees where the orbs actually ended up.
/// </summary>
[HarmonyPatch(typeof(NOrbManager), "TweenLayout")]
public static class OrbLayoutRelayoutPatch
{
    [HarmonyPostfix]
    public static void Postfix(NOrbManager __instance)
    {
        if (!__instance.IsLocal || __instance._curTween is not { } tween || !tween.IsValid())
            return;
        tween.Finished += AllyLayoutPatch.Relayout;
    }
}
