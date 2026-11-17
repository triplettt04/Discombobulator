using Discombobulator.DiscombobulatorCode.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Hooks the same spot the base game uses to preview orbs a held card will evoke
/// (NCardPlay.TryShowEvokingOrbs, called once the held card is confirmed playable),
/// and glows ready slotted relics when the card Siphons.
/// </summary>
[HarmonyPatch(typeof(NCardPlay), nameof(NCardPlay.TryShowEvokingOrbs))]
public static class SiphonReadyPreviewShowPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCardPlay __instance)
    {
        if (__instance.Card is { } card && SiphonReadyPreview.IsSiphonCard(card))
            SiphonReadyPreview.Show(card);
    }
}

/// <summary> Played or cancelled: NCardPlay.Cleanup is where the base game hides its evoke preview. </summary>
[HarmonyPatch(typeof(NCardPlay), nameof(NCardPlay.Cleanup))]
public static class SiphonReadyPreviewHidePatch
{
    [HarmonyPrefix]
    public static void Prefix() => SiphonReadyPreview.Hide();
}
