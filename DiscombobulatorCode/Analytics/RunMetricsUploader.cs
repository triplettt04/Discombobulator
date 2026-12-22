using System.Text;
using MegaCrit.Sts2.Core.Helpers;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Posts rows to the analytics Worker. A row that fails for a reason worth retrying (network, busy, server error) is
/// queued on disk and retried the next time an upload succeeds or the Discombobulator is picked. So is a row whose
/// schema the Worker doesn't know yet (the mod was released before the Worker was redeployed), until it does.
/// </summary>
internal static class RunMetricsUploader
{
    private static readonly HttpClient Client = CreateClient();

    private static bool _retrying;

    private const string UnknownSchemaMessage = "Missing or wrong: schema.";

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
        var outcome = await Send(row);
        if (outcome is Outcome.Retry or Outcome.Hold)
            AnalyticsStore.AddPending(row);
        if (outcome is not Outcome.Retry)
            RetryPending(); // We're online: a good moment to send what's queued
    }

    private static async Task RetryAll(List<(string Name, string Row)> pending)
    {
        _retrying = true;
        try
        {
            MainFile.Logger.Info($"Discombobulator analytics: retrying {pending.Count} queued upload(s).");
            foreach (var (name, row) in pending)
            {
                switch (await Send(row))
                {
                    case Outcome.Retry:
                        return;
                    case Outcome.Hold:
                        continue;
                    default:
                        AnalyticsStore.RemovePending(name);
                        break;
                }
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
        /// <summary> The Worker doesn't know the row's schema yet: keep the row until it's redeployed. </summary>
        Hold,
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
            int status = (int)response.StatusCode;
            if (status is 408 or 429 or >= 500)
                return Outcome.Retry;
            if (status == 422 || (status == 400 && body.Contains(UnknownSchemaMessage, StringComparison.Ordinal)))
                return Outcome.Hold;
            return Outcome.Rejected;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            MainFile.Logger.Warn($"Discombobulator analytics upload failed (network): {e.Message}");
            return Outcome.Retry;
        }
    }
}
