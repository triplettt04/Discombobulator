using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(RelicModel))]
public static class SlottedRelicHoverTipPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(RelicModel.HoverTips), MethodType.Getter)]
    public static void HoverTips(RelicModel __instance, ref IEnumerable<IHoverTip> __result) =>
        __result = AppendSlottedTip(__instance, __result);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(RelicModel.HoverTipsExcludingRelic), MethodType.Getter)]
    public static void HoverTipsExcludingRelic(RelicModel __instance, ref IEnumerable<IHoverTip> __result) =>
        __result = AppendSlottedTip(__instance, __result);

    private static IEnumerable<IHoverTip> AppendSlottedTip(RelicModel relic, IEnumerable<IHoverTip> tips)
    {
        if (CombatManager.Instance.IsInProgress)
            return tips;

        if (ViewingPlayer(relic) is not { } player || !SlottedRelicCatalog.CanSlot(player))
            return tips;

        if (!SlottedRelicCatalog.IsSlottable(relic))
            return tips.Append(SlottedRelicCatalog.UnslottableHoverTip);

        return SlottedRelicCatalog.SlottedHoverTip(relic) is { } slottedTip ? tips.Append(slottedTip) : tips;
    }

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