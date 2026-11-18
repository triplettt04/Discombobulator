using Discombobulator.DiscombobulatorCode.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(NRelicBasicHolder))]
public static class SlotRelicHolderTipPatch
{
    [HarmonyPostfix]
    [HarmonyPatch("OnFocus")]
    public static void OnFocus(NRelicBasicHolder __instance)
    {
        if (!SlotRelicScreen.TryGetHoverTips(__instance, out var slottedTips) || __instance._relic?.Model is not { } relic)
            return;

        List<IHoverTip> tips = [.. slottedTips, relic.HoverTip];
        NHoverTipSet.Remove(__instance);
        NHoverTipSet.CreateAndShow(__instance, tips)?.SetAlignmentForRelic(__instance._relic);
    }
}
