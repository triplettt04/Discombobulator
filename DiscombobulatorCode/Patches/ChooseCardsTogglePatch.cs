using Discombobulator.DiscombobulatorCode.Commands;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// On a choose-a-card screen that takes several picks (<see cref="ChooseCardsCmd"/>), clicking a card toggles it
/// instead of ending the choice, and skipping keeps the cards already highlighted.
/// </summary>
[HarmonyPatch(typeof(NChooseACardSelectionScreen))]
public static class ChooseCardsTogglePatch
{
    [HarmonyPatch(nameof(NChooseACardSelectionScreen.SelectHolder))]
    [HarmonyPrefix]
    public static bool SelectHolderPrefix(NChooseACardSelectionScreen __instance, NCardHolder cardHolder) =>
        !ChooseCardsCmd.TryToggle(__instance, cardHolder);

    [HarmonyPatch(nameof(NChooseACardSelectionScreen.OnSkipButtonReleased))]
    [HarmonyPrefix]
    public static bool SkipPrefix(NChooseACardSelectionScreen __instance) => !ChooseCardsCmd.TrySkip(__instance);
}
