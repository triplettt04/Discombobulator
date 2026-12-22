using MegaCrit.Sts2.Core.Modding;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Analytics files on this computer, in the mod's <see cref="ModStorage"/> folder:
/// runs.jsonl and last_run.json (every run and the latest one, kept when "Keep Run Stats on This Computer" is on)
/// and pending/ (uploads to retry).
/// Never throws: a failure is logged and dropped. ModStorage logs why a call was refused.
/// </summary>
internal static class AnalyticsStore
{
    private const int MaxPending = 20;
    private const string RunsFile = "runs.jsonl";
    private const string LastRunFile = "last_run.json";
    private const string PendingFolder = "pending";

    private static readonly object Lock = new();

    public static void AppendRun(string row) => Safely("save the run", storage =>
    {
        if (storage.AppendText(RunsFile, row + "\n"))
            MainFile.Logger.Info($"Discombobulator analytics: run saved to {RunsFile} in the mod's data folder.");
    });

    public static void WriteLastRun(string row) =>
        Safely($"write {LastRunFile}", storage => storage.WriteText(LastRunFile, row));

    public static void AddPending(string row) => Safely("queue the upload", storage =>
    {
        // Names start with the time, so this is oldest first
        var files = storage.List(PendingFolder).Order(StringComparer.Ordinal).ToList();
        // Keep the newest runs when the queue is full
        foreach (var old in files.Take(Math.Max(0, files.Count - MaxPending + 1)))
            storage.Delete(old);
        storage.WriteText($"{PendingFolder}/{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.json", row);
    });

    /// <summary> The queued uploads, oldest first. Name is what <see cref="RemovePending"/> takes. </summary>
    public static List<(string Name, string Row)> Pending()
    {
        var result = new List<(string, string)>();
        Safely("read queued uploads", storage =>
        {
            foreach (var name in storage.List(PendingFolder).Order(StringComparer.Ordinal))
                if (storage.ReadText(name) is { } row)
                    result.Add((name, row));
        });
        return result;
    }

    public static void RemovePending(string name) => Safely("remove a queued upload", storage => storage.Delete(name));

    private static void Safely(string what, Action<ModStorage> action)
    {
        try
        {
            lock (Lock)
                action(ModStorage.For(MainFile.ModId));
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Discombobulator analytics could not {what}: {e.Message}");
        }
    }
}
