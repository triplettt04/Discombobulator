using Discombobulator.DiscombobulatorCode.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(NCardPlay), nameof(NCardPlay.TryShowEvokingOrbs))]
public static class SiphonReadyPreviewShowPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCardPlay __instance)
    {
        if (__instance.Card is { } card && SiphonReadyPreview.AffectsSlottedRelics(card))
            SiphonReadyPreview.Show(card);
    }
}

[HarmonyPatch(typeof(NCardPlay), nameof(NCardPlay.Cleanup))]
public static class SiphonReadyPreviewHidePatch
{
    [HarmonyPrefix]
    public static void Prefix() => SiphonReadyPreview.Hide();
}
