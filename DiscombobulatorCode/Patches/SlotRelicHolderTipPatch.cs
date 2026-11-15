using Discombobulator.DiscombobulatorCode.Nodes;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(NRelicBasicHolder))]
public static class SlotRelicHolderTipPatch
{
    private const string AnchorName = "SlottedTipAnchor";

    /// <summary> Gap between the two sets, and kept from the screen edge. </summary>
    private const float Spacing = 10f;

    [HarmonyPostfix]
    [HarmonyPatch("OnFocus")]
    public static void OnFocus(NRelicBasicHolder __instance)
    {
        if (!SlotRelicScreen.TryGetHoverTips(__instance, out var slottedTips))
            return;

        var anchor = GetOrCreateAnchor(__instance);
        NHoverTipSet.Remove(anchor);
        var slottedSet = NHoverTipSet.CreateAndShow(anchor, slottedTips, HoverTipAlignment.None);
        if (slottedSet == null)
            return;

        PlaceBeside(__instance, slottedSet);
        // Sizes/positions can settle a frame later (alignment, overflow correction); place again then.
        Callable.From(() => PlaceBeside(__instance, slottedSet)).CallDeferred();
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnUnfocus")]
    public static void OnUnfocus(NRelicBasicHolder __instance)
    {
        if (__instance.GetNodeOrNull<Control>(AnchorName) is { } anchor)
            NHoverTipSet.Remove(anchor);
    }

    private static Control GetOrCreateAnchor(NRelicBasicHolder holder)
    {
        if (holder.GetNodeOrNull<Control>(AnchorName) is { } existing)
            return existing;

        var anchor = new Control { Name = AnchorName, MouseFilter = Control.MouseFilterEnum.Ignore };
        holder.AddChild(anchor);
        return anchor;
    }

    //TODO: Update to push the left hover tip when this overflows
    private static void PlaceBeside(NRelicBasicHolder holder, NHoverTipSet slottedSet)
    {
        if (!GodotObject.IsInstanceValid(holder) || !GodotObject.IsInstanceValid(slottedSet))
            return;
        if (!NHoverTipSet._activeHoverTips.TryGetValue(holder, out var relicSet) || !GodotObject.IsInstanceValid(relicSet))
            return;
        if (ContentRect(relicSet) is not { } relicRect || ContentRect(slottedSet) is not { } slottedRect)
            return;

        float viewportWidth = slottedSet.GetViewportRect().Size.X;
        float x = relicRect.End.X + Spacing;
        if (x + slottedRect.Size.X > viewportWidth - Spacing)
            x = relicRect.Position.X - Spacing - slottedRect.Size.X;

        slottedSet.GlobalPosition += new Vector2(x, relicRect.Position.Y) - slottedRect.Position;
    }

    private static Rect2? ContentRect(NHoverTipSet set)
    {
        Rect2? rect = null;
        foreach (Control? part in new Control?[] { set._textHoverTipContainer, set._cardHoverTipContainer })
        {
            if (part == null || !GodotObject.IsInstanceValid(part) || !part.IsVisibleInTree() || part.GetChildCount() == 0)
                continue;
            var partRect = part.GetGlobalRect();
            rect = rect is { } r ? r.Merge(partRect) : partRect;
        }
        return rect;
    }
}