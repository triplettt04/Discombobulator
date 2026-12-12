using BaseLib.Config;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Saves;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// The player's analytics consent. Asked once when the player first picks the Discombobulator, and again whenever
/// <see cref="CurrentVersion"/> goes up. Changing the Share toggle in the mod's settings also counts as an answer.
/// Not asked until an endpoint is configured, or while the game's own Upload Data setting is off.
/// </summary>
internal static class AnalyticsConsent
{
    /// <summary>
    /// Bump when the row starts holding a new kind of data, and update the prompt text to say what's new.
    /// Players who said yes to an older version stop uploading until they answer again.
    /// </summary>
    public const int CurrentVersion = 1;

    private const int SaveDelayMs = 1000;
    private const string Prefix = "DISCOMBOBULATOR-ANALYTICS_";

    private static bool _asking;
    private static bool _lastEnabled;

    /// <summary> Whether the player agreed to the current consent version. </summary>
    public static bool Granted =>
        DiscombobulatorConfig.AnalyticsEnabled && DiscombobulatorConfig.AnalyticsConsentVersion >= CurrentVersion;

    /// <summary> Watches the settings toggle, so turning sharing on or off there counts as an answer. </summary>
    public static void Initialize(ModConfig config)
    {
        _lastEnabled = DiscombobulatorConfig.AnalyticsEnabled;
        config.OnConfigReloaded += () => _lastEnabled = DiscombobulatorConfig.AnalyticsEnabled;
        config.ConfigChanged += (_, _) =>
        {
            if (DiscombobulatorConfig.AnalyticsEnabled == _lastEnabled)
                return;
            _lastEnabled = DiscombobulatorConfig.AnalyticsEnabled;
            Record(_lastEnabled, "settings");
        };
    }

    public static void AskOnce()
    {
        if (_asking || DiscombobulatorConfig.AnalyticsConsentVersion >= CurrentVersion || !AnalyticsEndpoint.IsConfigured
            || !SaveManager.Instance.PrefsSave.UploadData)
            return;
        _asking = true;
        TaskHelper.RunSafely(Ask());
    }

    /// <summary> Copies the anonymous id rows are filed under (<see cref="RunRow.PlayerHash"/>) to the clipboard. </summary>
    public static void CopyPlayerHash()
    {
        var hash = RunRow.PlayerHash();
        DisplayServer.ClipboardSet(hash);
        MainFile.Logger.Info($"Discombobulator analytics id copied to the clipboard: {hash}");
    }

    private static async Task Ask()
    {
        try
        {
            var answer = await ShowPopup(Prefix + "PROMPT",
                new LocString("main_menu_ui", "GENERIC_POPUP.cancel"),
                new LocString("main_menu_ui", "GENERIC_POPUP.confirm"));
            if (answer is not { } share)
                return;

            Record(share, "prompt");
            await ShowPopup(share ? Prefix + "ON" : Prefix + "OFF", null,
                new LocString("main_menu_ui", "GENERIC_POPUP.ok"));
        }
        finally
        {
            _asking = false;
        }
    }

    private static void Record(bool share, string via)
    {
        DiscombobulatorConfig.AnalyticsEnabled = share;
        DiscombobulatorConfig.AnalyticsConsentVersion = CurrentVersion;
        _lastEnabled = share;
        ModConfig.SaveDebounced<DiscombobulatorConfig>(SaveDelayMs);
        MainFile.Logger.Info($"Discombobulator analytics consent v{CurrentVersion} from {via}: sharing {(share ? "on" : "off")}.");
        if (share)
            RunMetricsUploader.RetryPending();
    }

    private static async Task<bool?> ShowPopup(string locKey, LocString? noButton, LocString yesButton)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        if (NModalContainer.Instance is not { OpenModal: null } modals || NGenericPopup.Create() is not { } popup)
            return null;

        modals.Add(popup);
        return await popup.WaitForConfirmation(
            new LocString("settings_ui", locKey + ".body"),
            new LocString("settings_ui", locKey + ".header"),
            noButton,
            yesButton);
    }
}
