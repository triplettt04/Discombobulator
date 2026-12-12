using Godot;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Analytics files on this computer, under user://discombobulator_analytics:
/// runs.jsonl and last_run.json (every run and the latest one, kept when "Keep Run Stats on This Computer" is on)
/// and pending/ (uploads to retry).
/// Never throws: a failure is logged and dropped.
/// </summary>
internal static class AnalyticsStore
{
    private const int MaxPending = 20;

    private static readonly object Lock = new();

    public static string Folder => ProjectSettings.GlobalizePath("user://discombobulator_analytics");
    private static string PendingFolder => Path.Combine(Folder, "pending");
    public static string RunsFile => Path.Combine(Folder, "runs.jsonl");

    public static void AppendRun(string row) => Safely("save the run", () =>
    {
        File.AppendAllText(RunsFile, row + "\n");
        MainFile.Logger.Info($"Discombobulator analytics: run saved to {RunsFile}");
    });

    public static void WriteLastRun(string row) =>
        Safely("write last_run.json", () => File.WriteAllText(Path.Combine(Folder, "last_run.json"), row));

    public static void AddPending(string row) => Safely("queue the upload", () =>
    {
        Directory.CreateDirectory(PendingFolder);
        var files = Directory.GetFiles(PendingFolder, "*.json").Order().ToList();
        // Keep the newest runs when the queue is full
        foreach (var old in files.Take(Math.Max(0, files.Count - MaxPending + 1)))
            File.Delete(old);
        File.WriteAllText(Path.Combine(PendingFolder, $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.json"), row);
    });

    public static List<(string Path, string Row)> Pending()
    {
        var result = new List<(string, string)>();
        Safely("read queued uploads", () =>
        {
            if (!Directory.Exists(PendingFolder))
                return;
            foreach (var file in Directory.GetFiles(PendingFolder, "*.json").Order())
                result.Add((file, File.ReadAllText(file)));
        });
        return result;
    }

    public static void RemovePending(string path) => Safely("remove a queued upload", () => File.Delete(path));

    private static void Safely(string what, Action action)
    {
        try
        {
            lock (Lock)
            {
                Directory.CreateDirectory(Folder);
                action();
            }
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Discombobulator analytics could not {what}: {e.Message}");
        }
    }
}
