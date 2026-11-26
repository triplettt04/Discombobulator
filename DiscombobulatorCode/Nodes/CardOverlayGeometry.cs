using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Positions of card parts, measured from the card's own nodes and expressed in an overlay's local coordinates,
/// so overlays line up regardless of how their container happens to be sized or laid out.
/// </summary>
public static class CardOverlayGeometry
{
    private static Transform2D ToLocal(CanvasItem overlay) => overlay.GetGlobalTransform().AffineInverse();

    /// <summary> Centre of the card (the origin of NCard's CardContainer). </summary>
    public static Vector2 CardCentre(CanvasItem overlay, NCard card) =>
        ToLocal(overlay) * card.Body.GetGlobalTransform().Origin;

    /// <summary>
    /// The enchantment tab's rect and whether it's currently shown. NCard positions the tab whether or not the card is
    /// enchanted (45px higher on cards without a star cost), so the rect is the enchantment slot either way.
    /// </summary>
    public static (Rect2 Rect, bool Visible)? EnchantmentTab(CanvasItem overlay, NCard card)
    {
        if (card.EnchantmentTab is not { } tab || !GodotObject.IsInstanceValid(tab))
            return null;

        Transform2D toOverlay = ToLocal(overlay) * tab.GetGlobalTransform();
        Vector2 topLeft = toOverlay * Vector2.Zero;
        Vector2 bottomRight = toOverlay * tab.Size;
        return (new Rect2(topLeft, bottomRight - topLeft), tab.Visible);
    }

    /// <summary>
    /// While the enchant animation plays (NCardEnchantVfx), the rect of the animated enchantment tab: a tab-sized rect
    /// centred on EnchantmentVfxOverride, which draws the tab in the middle of its texture. Null when no animation is shown.
    /// </summary>
    public static Rect2? EnchantmentVfxTab(CanvasItem overlay, NCard card)
    {
        if (card.EnchantmentVfxOverride is not { } vfx || !GodotObject.IsInstanceValid(vfx) || !vfx.Visible ||
            card.EnchantmentTab is not { } tab || !GodotObject.IsInstanceValid(tab))
            return null;

        Transform2D toOverlay = ToLocal(overlay) * vfx.GetGlobalTransform();
        Vector2 topLeft = toOverlay * ((vfx.Size - tab.Size) / 2);
        Vector2 bottomRight = toOverlay * ((vfx.Size + tab.Size) / 2);
        return new Rect2(topLeft, bottomRight - topLeft);
    }

    /// <summary> Left and right edges of the card's energy icon, or null if it isn't available. </summary>
    public static (float Left, float Right)? EnergyIconSpan(CanvasItem overlay, NCard card)
    {
        if (card._energyIcon is not { } icon || !GodotObject.IsInstanceValid(icon))
            return null;

        Transform2D toOverlay = ToLocal(overlay) * icon.GetGlobalTransform();
        return ((toOverlay * Vector2.Zero).X, (toOverlay * new Vector2(icon.Size.X, 0)).X);
    }
}
