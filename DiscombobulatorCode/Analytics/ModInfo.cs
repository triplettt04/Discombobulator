using MegaCrit.Sts2.Core.Modding;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary> This mod's manifest details, as the game loaded them. </summary>
internal static class ModInfo
{
    private static Mod? Self => ModManager.GetLoadedMods().FirstOrDefault(m => m.manifest?.id == MainFile.ModId);

    public static string Version => Self?.manifest?.version ?? "unknown";

    /// <summary> ModsDirectory (a manual or dev install) or SteamWorkshop. </summary>
    public static string Source => Self?.modSource.ToString() ?? "unknown";
}
