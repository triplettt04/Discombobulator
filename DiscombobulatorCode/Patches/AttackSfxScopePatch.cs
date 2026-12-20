using Discombobulator.DiscombobulatorCode.Audio;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Tracks which attack is executing, so the Discombobulator's attack sound (read when each hit's "Attack" animation plays)
/// can match that attack's tier and damage. See <see cref="ContraptionSfx.CurrentAttackSfx"/>.
/// </summary>
[HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.Execute))]
static class AttackSfxScopePatch
{
    private static void Prefix(AttackCommand __instance) => ContraptionSfx.Begin(__instance);

    private static void Postfix(AttackCommand __instance, ref Task<AttackCommand> __result) =>
        __result = EndAfter(__instance, __result);

    private static async Task<AttackCommand> EndAfter(AttackCommand command, Task<AttackCommand> execution)
    {
        try
        {
            return await execution;
        }
        finally
        {
            ContraptionSfx.End(command);
        }
    }
}
