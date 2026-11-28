using Discombobulator.DiscombobulatorCode.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Adds <see cref="SlottedRelicsTopBarButton"/> to the top bar, just left of the map button, when a run starts or loads.
/// </summary>
[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
public static class SlottedRelicsTopBarPatch
{
    [HarmonyPostfix]
    public static void Postfix(NTopBar __instance, IRunState runState)
    {
        if (__instance._player is not { } player || __instance.Deck.GetParent() is not { } container)
            return;
        if (container.GetNodeOrNull(SlottedRelicsTopBarButton.NodeName) != null)
            return;

        var button = SlottedRelicsTopBarButton.Create(player);
        container.AddChild(button);
        container.MoveChild(button, __instance.Map.GetIndex());
        button.Initialize(__instance._capstoneContainer);
    }
}
