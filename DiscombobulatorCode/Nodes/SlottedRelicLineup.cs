using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Orbs;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// The player's character with their relic slots (orbs) around it, as shown outside combat.
/// Used by <see cref="SlotRelicScreen"/> (rest site) and <see cref="SlottedRelicViewScreen"/> (top bar).
/// Filled slots show the relic's merged tip (<see cref="SlottedRelicTips.ForSlot"/>), empty ones
/// <see cref="SlottedRelicTips.EmptySlot"/>.
/// </summary>
public static class SlottedRelicLineup
{
    private const float FallbackIconSize = 94f * 0.35f;

    /// <summary> One slot: its orb, and the relic slotted in it (null if empty). </summary>
    public readonly record struct Slot(NOrb Orb, DiscombobulatorSlottedRelic? Current);

    /// <summary>
    /// Adds the character and its slots to <paramref name="parent"/>, with the character's feet at
    /// <paramref name="anchor"/> (fractions of the parent's size). Returns the slots in order.
    /// </summary>
    public static List<Slot> Build(Control parent, Player player, Vector2 anchor)
    {
        // Anchor point for the character's feet
        var feet = new Control { Name = "CharacterAnchor", MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(feet);
        feet.AnchorLeft = feet.AnchorRight = anchor.X;
        feet.AnchorTop = feet.AnchorBottom = anchor.Y;
        feet.OffsetLeft = feet.OffsetRight = feet.OffsetTop = feet.OffsetBottom = 0;

        NCreatureVisuals? visuals = null;
        try
        {
            visuals = player.Character.CreateVisuals();
            feet.AddChild(visuals);
            ContraptionSockets.Bind(visuals, player);
            if (visuals.HasSpineAnimation)
                visuals.SpineBody?.GetAnimationState().SetAnimation("idle_loop");
        }
        catch (Exception e)
        {
            Log.Warn("Slotted relics: couldn't create character visuals: " + e.Message);
        }

        // The base game's orb manager node (orb_manager.tscn), so the orbs sit in its own "Orbs" container like in
        // combat. Out of combat it has no creature, so it's only used for layout: its combat listeners are detached
        // and the orbs are added to its container directly (not to its orb list).
        var manager = PreloadManager.Cache.GetScene(NOrbManager.ScenePath)
            .Instantiate<NOrbManager>(PackedScene.GenEditState.Disabled);
        manager.IsLocal = true;
        manager.MouseFilter = Control.MouseFilterEnum.Ignore;
        feet.AddChild(manager);
        CombatManager.Instance.StateTracker.CombatStateChanged -= manager.OnCombatStateChanged;
        CombatManager.Instance.CombatSetUp -= manager.OnCombatSetup;

        // Same as NCreature.SetOrbManagerPosition (private, and needs a combat NCreature).
        if (visuals != null && GodotObject.IsInstanceValid(visuals.OrbPosition))
        {
            manager.Scale = visuals.Scale.X > 1f ? Vector2.One : visuals.Scale.Lerp(Vector2.One, 0.5f);
            manager.Position = visuals.Position + visuals.OrbPosition.Position * Mathf.Min(visuals.Scale.X, 1.25f);
        }
        else
            manager.Position = new Vector2(0, -400);

        var orbRoot = manager._orbContainer;

        var slottedIds = SlottedRelicCatalog.SlottedIds(player);
        int count = SlottedRelicCatalog.SlotCount(player);

        // Same arc as NOrbManager.TweenLayout (local player).
        float angle = 125f;
        float step = count > 1 ? 125f / (count - 1) : 0f;
        float radius = Mathf.Lerp(225f, 300f, (count - 3) / 7f);

        var slots = new List<Slot>(count);
        for (int i = 0; i < count; i++)
        {
            var current = i < slottedIds.Count
                ? SlottedRelicCatalog.Create(slottedIds[i], player)
                : null;

            var orb = current != null ? NOrb.Create(true, current) : NOrb.Create(true);
            orbRoot.AddChild(orb);

            float rad = Mathf.DegToRad(-25f - angle);
            orb.Position = new Vector2(-Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
            angle -= step;

            if (current != null)
            {
                ShowSlottedRelic(orb, current);
                NodeHoverTips.Set(orb, [SlottedRelicTips.ForSlot(player, current)]);
            }
            else
            {
                HideOrbValues(orb);
                NodeHoverTips.Set(orb, [SlottedRelicTips.EmptySlot]);
            }

            slots.Add(new Slot(orb, current));
        }
        return slots;
    }

    /// <summary> Hide empty orb slots' passive/evoke labels </summary>
    private static void HideOrbValues(NOrb orb)
    {
        orb._labelContainer.Visible = false;
        orb._passiveLabel.Visible = false;
        orb._evokeLabel.Visible = false;
    }

    private static void ShowSlottedRelic(NOrb orb, DiscombobulatorSlottedRelic slotted)
    {
        Node2D? sprite = null;
        try
        {
            sprite = slotted.CreateCustomSprite();
        }
        catch (Exception e)
        {
            Log.Warn($"Slotted relics: {slotted.Id} sprite failed ({e.Message}); using the relic icon only");
        }

        if (sprite == null)
        {
            var texture = ResourceLoader.Load<Texture2D>(slotted.CustomIconPath);
            var size = texture?.GetSize() ?? Vector2.One;
            sprite = new Sprite2D
            {
                Texture = texture,
                Scale = Vector2.One * (FallbackIconSize / Mathf.Max(1f, Mathf.Max(size.X, size.Y)))
            };
        }
        orb._visualContainer.AddChild(sprite);
        sprite.Position = Vector2.Zero;

        orb._labelContainer.Visible = true;
        orb._passiveLabel.Visible = true;
        orb._evokeLabel.Visible = true;
        orb._passiveLabel.SetTextAutoSize(slotted.MaxCooldown.ToString());
        orb._evokeLabel.SetTextAutoSize(slotted.CurrentCooldown.ToString());

        if (!slotted.HasInfiniteCooldown) 
            return;
        
        orb._passiveLabel.SetTextAutoSize("∞");
        if (slotted.CurrentCooldown != 0)
            orb._evokeLabel.SetTextAutoSize("∞");
    }
}
