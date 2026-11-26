using Discombobulator.DiscombobulatorCode.Nodes;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Shows <see cref="NodeHoverTips"/> instead of a node's normal tips when it has an entry. One patch per node type,
/// each re-showing the tips the way that node's own OnFocus does.
/// </summary>
[HarmonyPatch(typeof(NRelicBasicHolder), "OnFocus")]
public static class CustomRelicHolderTipPatch
{
    [HarmonyPostfix]
    public static void Postfix(NRelicBasicHolder __instance)
    {
        if (!NodeHoverTips.TryGet(__instance, out var tips) || __instance._relic is not { } relic)
            return;

        NHoverTipSet.Remove(__instance);
        NHoverTipSet.CreateAndShow(__instance, tips)?.SetAlignmentForRelic(relic);
    }
}

[HarmonyPatch(typeof(NOrb), "OnFocus")]
public static class CustomOrbTipPatch
{
    [HarmonyPostfix]
    public static void Postfix(NOrb __instance)
    {
        if (!NodeHoverTips.TryGet(__instance, out var tips) || __instance._bounds is not { } bounds ||
            !GodotObject.IsInstanceValid(bounds))
            return;

        NHoverTipSet.Remove(bounds);
        NHoverTipSet.CreateAndShow(bounds, tips, HoverTip.GetHoverTipAlignment(bounds))?.SetFollowOwner();
    }
}
