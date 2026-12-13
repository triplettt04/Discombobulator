using Discombobulator.DiscombobulatorCode.Analytics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary> Builds an analytics row for abandoned runs, which never reach <c>ModManager.OnMetricsUpload</c>. </summary>
[HarmonyPatch(typeof(RunHistoryUtilities), nameof(RunHistoryUtilities.CreateRunHistoryEntry))]
public static class AbandonedRunAnalyticsPatch
{
    [HarmonyPostfix]
    public static void Postfix(SerializableRun __0, bool __2)
    {
        if (__2)
            DiscombobulatorMetrics.OnRunAbandoned(__0);
    }
}
