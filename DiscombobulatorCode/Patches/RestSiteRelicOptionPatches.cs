using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Rest site options are generated once when the room is entered, so slotting a relic that adds an option (Girya's
/// Lift, Shovel's Dig, ...) would leave that option behind. This remembers which relic added each option and drops the
/// options whose relic has left the inventory after each choice. Choices run on every client in the same order, so
/// option indexes stay in sync in multiplayer.
/// </summary>
public static class RestSiteRelicOptions
{
    private static readonly ConditionalWeakTable<RestSiteOption, RelicModel> Sources = new();

    /// <summary>
    /// Same as the original hook, but records the relic behind each option it adds.
    /// </summary>
    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyRestSiteOptions))]
    public static class ModifyRestSiteOptionsPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(IRunState runState, Player player, ICollection<RestSiteOption> options,
            ref IEnumerable<AbstractModel> __result)
        {
            var modifiers = new List<AbstractModel>();
            foreach (var listener in runState.IterateHookListeners(null))
            {
                var before = listener is RelicModel
                    ? new HashSet<RestSiteOption>(options, ReferenceEqualityComparer.Instance)
                    : null;
                if (!listener.TryModifyRestSiteOptions(player, options))
                    continue;

                modifiers.Add(listener);
                if (listener is RelicModel relic && before != null)
                {
                    foreach (var option in options.Where(o => !before.Contains(o)))
                        Sources.AddOrUpdate(option, relic);
                }
            }

            __result = modifiers;
            return false;
        }
    }

    /// <summary>
    /// After a successful choice (e.g. slotting a relic), removes options whose relic is no longer in the inventory.
    /// The room rebuilds its buttons once this task finishes, so they disappear straight away.
    /// </summary>
    [HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.ChooseOption))]
    public static class ChooseOptionPatch
    {
        [HarmonyPostfix]
        public static void Postfix(RestSiteSynchronizer __instance, Player player, ref Task<bool> __result) =>
            __result = PruneAfter(__result, __instance, player);
    }

    private static async Task<bool> PruneAfter(Task<bool> choice, RestSiteSynchronizer synchronizer, Player player)
    {
        bool success = await choice;
        if (success)
            PruneOrphanedOptions(synchronizer, player);
        return success;
    }

    private static void PruneOrphanedOptions(RestSiteSynchronizer synchronizer, Player player)
    {
        int slot = synchronizer._playerCollection.GetPlayerSlotIndex(player);
        if (slot < 0 || slot >= synchronizer._restSites.Count)
            return;

        var site = synchronizer._restSites[slot];
        if (site.completionTaskSource.Task.IsCompleted)
            return;

        int removed = site.options.RemoveAll(o => Sources.TryGetValue(o, out var relic) && !player.Relics.Contains(relic));
        if (removed == 0)
            return;

        site.hoveredOptionIndex = null;
        if (site.options.Count == 0)
            site.completionTaskSource.TrySetResult();
    }
}
