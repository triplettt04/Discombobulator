using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Upgrades;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Runs relic upgrade effects queued while combat was ending (Tinkerer's Pouch upgrades at combat end, when card
/// upgrades are ignored and screens can't open): just before that combat's rewards are offered, or, for combats
/// without rewards, on entering the next non-combat room. A relic obtained already upgraded (Black Star+, Shovel+)
/// runs its queued effects right after its own pickup effect.
/// </summary>
internal static class RelicUpgradeEffectPatches
{
    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatRewardOffered))]
    internal static class BeforeRewardsPatch
    {
        private static void Postfix(RewardsSet rewards, ref Task __result) =>
            __result = UpgradePatching.Then(__result, () => RelicUpgrades.RunUpgradeEffects(rewards.Player));
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterRoomEntered))]
    internal static class RoomEnteredPatch
    {
        private static void Postfix(IRunState runState, AbstractRoom room, ref Task __result)
        {
            if (room is CombatRoom)
                return;
            __result = UpgradePatching.Then(__result, async () =>
            {
                foreach (var player in runState.Players)
                    await RelicUpgrades.RunUpgradeEffects(player);
            });
        }
    }

    [HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Obtain), typeof(RelicModel), typeof(Player), typeof(int))]
    internal static class ObtainPatch
    {
        private static void Postfix(RelicModel relic, ref Task<RelicModel> __result) =>
            __result = RunAfter(__result, relic);

        private static async Task<RelicModel> RunAfter(Task<RelicModel> obtain, RelicModel relic)
        {
            var obtained = await obtain;
            await RelicUpgrades.RunUpgradeEffects(relic);
            return obtained;
        }
    }
}
