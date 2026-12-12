using BaseLib.Config;

namespace Discombobulator.DiscombobulatorCode;

[ConfigHoverTipsByDefault]
public class DiscombobulatorConfig : SimpleModConfig
{
    /// <summary> Adds "(base + bonus)" after modified Damage and Block numbers in card text (VerboseCardNumberPatch). </summary>
    [ConfigSection("Cards")]
    public static bool ShowValueBreakdown { get; set; } = true;

    /// <summary> Shows the Damage/Block tabs on the side of cards (CardValueTabs). </summary>
    [ConfigSection("Cards")]
    public static bool ShowValueTabs { get; set; } = true;

    /// <summary> Shows the die on cards that have Reroll (RerollOverlay). </summary>
    [ConfigSection("Cards")]
    public static bool ShowRerollDie { get; set; } = true;

    /// <summary> Keeps a copy of each finished Discombobulator run's analytics row on this computer (Analytics/AnalyticsStore). </summary>
    [ConfigSection("Analytics")]
    public static bool SaveRunsLocally { get; set; } = true;

    /// <summary>
    /// Uploads anonymous run analytics. Off until the player opts in, from the prompt or right here (Analytics/AnalyticsConsent).
    /// Hidden while no endpoint is set, since it would do nothing.
    /// </summary>
    [ConfigSection("Analytics")]
    [ConfigVisibleIf(nameof(AnalyticsEndpointSet))]
    public static bool AnalyticsEnabled { get; set; } = false;

    /// <summary> Copies this install's anonymous analytics id, so a player can ask for their rows to be deleted. </summary>
    [ConfigSection("Analytics")]
    [ConfigButton("CopyId")]
    [ConfigVisibleIf(nameof(AnalyticsEndpointSet))]
    public static void CopyAnalyticsId() => Analytics.AnalyticsConsent.CopyPlayerHash();

    /// <summary>
    /// The <see cref="Analytics.AnalyticsConsent.CurrentVersion"/> the player last answered, from the prompt or the toggle above.
    /// 0 = never asked. Uploads pause, and the prompt shows again, when it's behind the current version.
    /// </summary>
    [ConfigHideInUI]
    [ConfigIgnoreRestoreDefaults]
    public static int AnalyticsConsentVersion { get; set; } = 0;

    private static bool AnalyticsEndpointSet() => Analytics.AnalyticsEndpoint.IsConfigured;
}
