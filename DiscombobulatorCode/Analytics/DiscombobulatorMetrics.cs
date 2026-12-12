using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Entry point for run analytics. The game raises <see cref="ModManager.OnMetricsUpload"/> at the end of a modded run,
/// in place of its own upload, only when its Upload Data setting is on, the run wasn't abandoned and it isn't the
/// player's first run. It runs on the main thread while the run state is still alive. The row is saved locally and,
/// once the player has opted in, uploaded.
/// </summary>
internal static class DiscombobulatorMetrics
{
    public static void Initialize()
    {
        ModManager.OnMetricsUpload += OnMetricsUpload;
    }

    public static bool ShouldUpload => AnalyticsConsent.Granted && AnalyticsEndpoint.IsConfigured;

    private static void OnMetricsUpload(SerializableRun run, bool isVictory, ulong localPlayerId)
    {
        try
        {
            Handle(run, isVictory, localPlayerId);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Discombobulator analytics failed to build the run row: {e}");
        }
    }

    private static void Handle(SerializableRun run, bool isVictory, ulong localPlayerId)
    {
        bool upload = ShouldUpload;
        bool keep = DiscombobulatorConfig.SaveRunsLocally;
        if (!upload && !keep)
            return;
        if (run.IsCustomGame)
            return;

        var discoId = ModelDb.GetId<Character.Discombobulator>();
        if (run.Players.All(p => p.CharacterId != discoId))
            return;

        var me = run.Players.FirstOrDefault(p => p.NetId == localPlayerId);
        if (me == null)
            return;

        var live = RunManager.Instance.State?.GetPlayer(localPlayerId);
        if (live == null)
            MainFile.Logger.Warn("Discombobulator analytics: run state already gone; slotted relics and counters are left out.");

        var row = RunRow.Build(run, isVictory, me, live).ToJsonString();
        if (keep)
        {
            AnalyticsStore.WriteLastRun(row);
            AnalyticsStore.AppendRun(row);
        }
        if (upload)
            RunMetricsUploader.Upload(row);
    }
}
