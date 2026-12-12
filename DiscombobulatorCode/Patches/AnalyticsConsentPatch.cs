using System.Reflection;
using Discombobulator.DiscombobulatorCode.Analytics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Asks for analytics consent the first time the Discombobulator is picked, on any character select screen
/// (standard, custom, Dread and Blitz all implement <see cref="ICharacterSelectButtonDelegate"/>).
/// </summary>
[HarmonyPatch]
public static class AnalyticsConsentPatch
{
    private static bool _retried;

    // Every concrete SelectCharacter in the game; a screen missing in some game version is skipped, not an error
    private static IEnumerable<MethodBase> TargetMethods() =>
        AccessTools.GetTypesFromAssembly(typeof(ICharacterSelectButtonDelegate).Assembly)
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ICharacterSelectButtonDelegate).IsAssignableFrom(t))
            .Select(t => AccessTools.DeclaredMethod(t, "SelectCharacter"))
            .Where(m => m != null)
            .Cast<MethodBase>();

    // Skip the patch, rather than fail the mod's other patches, if no screen matches
    private static bool Prepare() => TargetMethods().Any();

    // __args: the parameter is a button in some game versions and the character in others
    [HarmonyPostfix]
    public static void Postfix(object[] __args)
    {
        try
        {
            var character = __args.FirstOrDefault() switch
            {
                CharacterModel model => model,
                NCharacterSelectButton button => button.Character,
                _ => null,
            };
            if (character is not Character.Discombobulator)
                return;
            AnalyticsConsent.AskOnce();
            // Here rather than at mod load, so the config is surely loaded and the network isn't hit at startup
            if (!_retried)
            {
                _retried = true;
                RunMetricsUploader.RetryPending();
            }
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Discombobulator analytics consent check failed: {e.Message}");
        }
    }
}
