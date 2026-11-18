using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(RunHistoryUtilities), nameof(RunHistoryUtilities.CreateRunHistoryEntry))]
public static class SlottedRelicRunHistoryPatch
{
    [HarmonyPrefix]
    public static void Prefix(SerializableRun run)
    {
        var state = RunManager.Instance?.State;
        if (state == null)
            return;

        foreach (var serializablePlayer in run.Players)
        {
            var player = state.GetPlayer(serializablePlayer.NetId);
            if (player == null)
                continue;

            var slottedIds = SlottedRelicCatalog.SlottedIds(player);
            if (slottedIds.Count == 0)
                continue;

            serializablePlayer.Relics =
            [
                .. serializablePlayer.Relics,
                .. slottedIds.Select(id => new SerializableRelic { Id = id })
            ];
        }
    }
}
