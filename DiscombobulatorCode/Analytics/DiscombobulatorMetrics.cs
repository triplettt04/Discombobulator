 using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Entry point for run analytics. The game raises <see cref="ModManager.OnMetricsUpload"/> at the end of a modded run,
/// in place of its own upload, only when its Upload Data setting is on, the run wasn't abandoned and it isn't the
/// player's first run. It runs on the main thread while the run state is still alive. Abandoned runs never reach that
/// hook, so <see cref="OnRunAbandoned"/> (called from <c>AbandonedRunAnalyticsPatch</c>) applies the same checks itself.
/// The row is saved locally and, once the player has opted in, uploaded.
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
            Handle(run, isVictory, abandoned: false, localPlayerId);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Discombobulator analytics failed to build the run row: {e}");
        }
    }

    /// <summary>
    /// A run was abandoned, from the pause menu (the run state is still alive) or from the main menu (only the save is
    /// left: the player is rebuilt from it). Runs only where the game itself would have uploaded the run.
    /// </summary>
    public static void OnRunAbandoned(SerializableRun run)
    {
        try
        {
            if (!GameWouldUpload())
                return;
            Handle(run, isVictory: false, abandoned: true, LocalPlayerId(run));
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Discombobulator analytics failed to build the abandoned run's row: {e}");
        }
    }

    /// <summary> The game's own checks before it uploads run metrics (MetricUtilities), other than the abandon one. </summary>
    private static bool GameWouldUpload() =>
        ReleaseInfoManager.Instance.ReleaseInfo != null
        && SaveManager.Instance.PrefsSave.UploadData
        && !OS.HasFeature("editor")
        && SaveManager.Instance.Progress.GetTotalNumberOfRuns() > 1;

    private static ulong LocalPlayerId(SerializableRun run) =>
        run.Players.Count == 1
            ? run.Players[0].NetId
            : LocalContext.NetId ?? PlatformUtil.GetLocalPlayerId(run.PlatformType);

    /// <summary>
    /// Rebuilds the player from the save, for a run abandoned from the main menu where no run state is left.
    /// BaseLib loads the mod's saved fields (counters, slotted relics) onto it, as it does when a run is continued.
    /// </summary>
    private static Player? FromSave(SerializablePlayer me)
    {
        try
        {
            return Player.FromSerializable(me);
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Discombobulator analytics could not rebuild the player from the save: {e.Message}");
            return null;
        }
    }

    private static void Handle(SerializableRun run, bool isVictory, bool abandoned, ulong localPlayerId)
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

        var live = RunManager.Instance.State?.GetPlayer(localPlayerId) ?? FromSave(me);
        if (live == null)
            MainFile.Logger.Warn("Discombobulator analytics: run state already gone; slotted relics and counters are left out.");

        var row = RunRow.Build(run, isVictory, abandoned, me, live).ToJsonString();
        if (keep)
        {
            AnalyticsStore.WriteLastRun(row);
            AnalyticsStore.AppendRun(row);
        }
        if (upload)
            RunMetricsUploader.Upload(row);
    }
}
