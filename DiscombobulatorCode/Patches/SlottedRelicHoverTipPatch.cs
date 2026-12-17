using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(RelicModel))]
public static class SlottedRelicHoverTipPatch
{
    // Last, so the slotted section can go above the "from which mod" line BaseLib adds to the relic's tip.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(nameof(RelicModel.HoverTips), MethodType.Getter)]
    public static void HoverTips(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        if (!ShowsSlotted(__instance))
            return;

        var tips = __result.ToList();
        int own = tips.FindIndex(t => t.CanonicalModel is RelicModel relic && relic.Id == __instance.Id);
        if (own < 0)
            return;

        tips[own] = SlottedRelicTips.Merge(tips[own], __instance);
        __result = tips;
    }

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(nameof(RelicModel.HoverTipsExcludingRelic), MethodType.Getter)]
    public static void HoverTipsExcludingRelic(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        if (ShowsSlotted(__instance))
            __result = __result.Prepend(SlottedRelicTips.Standalone(__instance));
    }

    private static bool ShowsSlotted(RelicModel relic) =>
        ViewingPlayer(relic) is { } player && SlottedRelicCatalog.CanSlot(player);

    private static Player? ViewingPlayer(RelicModel relic)
    {
        if (relic.IsMutable && relic._owner is { } owner)
            return owner;

        try
        {
            return LocalContext.GetMe(RunManager.Instance.State);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}