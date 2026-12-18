using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Ancients don't offer relics the player already owns (in their inventory or slotted). The base game never needs
/// this, but the Relic Shrine can hand out Ancient energy relics (Sozu, Very Hot Cocoa...) before their Ancient shows
/// up. Every Ancient but Neow filters its offers through AllowedOptions, directly or via GetOptionsFromThreePools.
/// </summary>
[HarmonyPatch(typeof(AncientEventModel), "AllowedOptions")]
public static class AncientOwnedRelicPatch
{
    [HarmonyPostfix]
    public static void Postfix(AncientEventModel __instance, List<EventOption> __result)
    {
        if (__instance.Owner is not { } owner)
            return;

        var owned = owner.Relics.Select(r => r.Id)
            .Concat(SlottedRelicCatalog.SlottedIds(owner))
            .ToHashSet();
        __result.RemoveAll(o => o.Relic is { } relic && owned.Contains(relic.Id));
    }
}
