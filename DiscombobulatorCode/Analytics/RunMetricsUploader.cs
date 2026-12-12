using System.Text;
using MegaCrit.Sts2.Core.Helpers;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Posts rows to the analytics Worker. A row that fails for a reason worth retrying (network, busy, server error) is
/// queued on disk and retried the next time an upload succeeds or the Discombobulator is picked.
/// </summary>
internal static class RunMetricsUploader
{
    private static readonly HttpClient Client = CreateClient();

    private static bool _retrying;

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        // Without validation: a version string with odd characters must not break the client
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", $"Discombobulator/{ModInfo.Version}");
        return client;
    }

    public static void Upload(string row) => TaskHelper.RunSafely(UploadThenFlush(row));

    /// <summary> Retries uploads that failed earlier. Does nothing while a retry is already running. </summary>
    public static void RetryPending()
    {
        if (!DiscombobulatorMetrics.ShouldUpload || _retrying)
            return;
        var pending = AnalyticsStore.Pending();
        if (pending.Count > 0)
            TaskHelper.RunSafely(RetryAll(pending));
    }

    private static async Task UploadThenFlush(string row)
    {
        if (await Send(row) is Outcome.Retry)
            AnalyticsStore.AddPending(row);
        else
            RetryPending(); // We're online: a good moment to send what's queued
    }

    private static async Task RetryAll(List<(string Path, string Row)> pending)
    {
        _retrying = true;
        try
        {
            MainFile.Logger.Info($"Discombobulator analytics: retrying {pending.Count} queued upload(s).");
            foreach (var (path, row) in pending)
            {
                if (await Send(row) is Outcome.Retry)
                    return; // Still offline or busy: keep the rest for next time
                AnalyticsStore.RemovePending(path);
            }
        }
        finally
        {
            _retrying = false;
        }
    }

    private enum Outcome
    {
        /// <summary> Stored, or already stored. </summary>
        Sent,
        /// <summary> The server refused this row for good (e.g. it failed validation): retrying won't help. </summary>
        Rejected,
        /// <summary> Offline, timed out, rate limited or a server error: keep the row and try again later. </summary>
        Retry,
    }

    private static async Task<Outcome> Send(string row)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, AnalyticsEndpoint.RunsUrl);
            request.Content = new StringContent(row, Encoding.UTF8, "application/json");
            using var response = await Client.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                MainFile.Logger.Info("Discombobulator analytics: run uploaded.");
                return Outcome.Sent;
            }

            var body = await response.Content.ReadAsStringAsync();
            MainFile.Logger.Warn($"Discombobulator analytics upload refused ({(int)response.StatusCode}): {body}");
            return (int)response.StatusCode is 408 or 429 or >= 500 ? Outcome.Retry : Outcome.Rejected;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            MainFile.Logger.Warn($"Discombobulator analytics upload failed (network): {e.Message}");
            return Outcome.Retry;
        }
    }
}
