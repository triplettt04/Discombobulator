namespace Discombobulator.DiscombobulatorCode.Analytics;

internal static class AnalyticsEndpoint
{
    /// <summary> The Worker's POST url (see analytics/README.md). Empty until it's deployed: nothing is uploaded and no consent prompt shows. </summary>
    private const string DeployedRunsUrl = "https://runs.discombobulator-analytics.workers.dev/runs";

    /// <summary> Set this environment variable (e.g. http://localhost:8787/runs) to test against a local Worker. </summary>
    private const string OverrideVariable = "DISCOMBOBULATOR_ANALYTICS_URL";

    public static string RunsUrl =>
        System.Environment.GetEnvironmentVariable(OverrideVariable) is { Length: > 0 } url ? url : DeployedRunsUrl;

    public static bool IsConfigured => RunsUrl.Length > 0;
}
