using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Multiplayer fix: every player creature (the local one included) gets an NMultiplayerPlayerIntentHandler centred on
/// its IntentPos. When a card pauses for a player choice (e.g. Siphon), the handler reparents its <c>_hitbox</c> into
/// the combat UI's play container at that spot, which draws above the creatures and swallows clicks on the top orb
/// slot (the orb arc is also built around IntentPos). For the local player that hitbox does nothing (its signals and
/// hover tips are only wired up for remote players), so let the mouse pass through it. Reparent keeps the filter.
/// </summary>
[HarmonyPatch(typeof(NMultiplayerPlayerIntentHandler), nameof(NMultiplayerPlayerIntentHandler._Ready))]
public static class LocalIntentHitboxPassthroughPatch
{
    [HarmonyPostfix]
    public static void Postfix(NMultiplayerPlayerIntentHandler __instance)
    {
        if (LocalContext.IsMe(__instance._player) && GodotObject.IsInstanceValid(__instance._hitbox))
            __instance._hitbox.MouseFilter = Control.MouseFilterEnum.Ignore;
    }
}