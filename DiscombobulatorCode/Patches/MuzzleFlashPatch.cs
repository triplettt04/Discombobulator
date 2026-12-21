using Discombobulator.DiscombobulatorCode.Audio;
using Discombobulator.DiscombobulatorCode.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Hides the Discombobulator's barrel "bang" on hits that deal 0 damage, the same hits that play
/// <see cref="ContraptionSfx.NoShot"/>. Runs as each hit's "Attack" animation is triggered, just before its sound.
/// </summary>
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.TriggerAnim))]
static class MuzzleFlashPatch
{
    private static void Prefix(Creature creature, string triggerName)
    {
        if (triggerName != "Attack" || creature.Player?.Character is not Character.Discombobulator || creature.IsDead)
            return;
        ContraptionAnim.SetMuzzleFlash(creature, !ContraptionSfx.CurrentAttackIsNoShot());
    }
}
