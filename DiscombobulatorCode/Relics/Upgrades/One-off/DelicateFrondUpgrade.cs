using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The Potions that fill your empty slots are never Common. </summary>
public class DelicateFrondUpgrade : UpgradedFlagUpgrade<DelicateFrond>
{
    private const int MaxRolls = 100;

    private sealed class Fill(DelicateFrond frond)
    {
        public readonly DelicateFrond Frond = frond;
        public bool Rolled;
    }

    /// <summary> Set while an upgraded Delicate Frond's hook runs. </summary>
    private static readonly HookScope<Fill> Filling = new();

    private static bool _rerolling;

    [HarmonyPatch(typeof(DelicateFrond), nameof(DelicateFrond.BeforeCombatStart))]
    internal static class HookPatch
    {
        private static void Prefix(DelicateFrond __instance, out (Fill? Outer, Fill? Mine) __state)
        {
            var mine = IsUpgraded(__instance) && __instance.Owner.HasOpenPotionSlots ? new Fill(__instance) : null;
            __state = (mine != null ? Filling.Enter(mine) : Filling.Current, mine);
        }

        // The hook rolls at least once whenever a slot is open; no roll means the game rolls some other way now.
        private static void Postfix((Fill? Outer, Fill? Mine) __state, ref Task __result)
        {
            if (__state.Mine is not { } mine)
                return;
            __result = UpgradePatching.Then(__result, () =>
            {
                if (!mine.Rolled)
                    MainFile.Logger.Warn("Delicate Frond filled slots without the expected potion roll; its upgrade did nothing.");
                return Task.CompletedTask;
            });
        }

        private static void Finalizer((Fill? Outer, Fill? Mine) __state) => Filling.Exit(__state.Outer);
    }

    /// <summary>
    /// While filling, rolls again for each Common. Patches the plural method: the singular one the hook calls is a
    /// one-line wrapper the JIT may inline, which would bypass a patch on it.
    /// </summary>
    [HarmonyPatch(typeof(PotionFactory), nameof(PotionFactory.CreateRandomPotionsOutOfCombat))]
    internal static class RollPatch
    {
        private static void Postfix(Player player, Rng rng, IEnumerable<PotionModel>? blacklist,
            ref IEnumerable<PotionModel> __result)
        {
            if (_rerolling || Filling.Current is not { } fill || player != fill.Frond.Owner)
                return;
            fill.Rolled = true;

            var potions = __result.ToList();
            _rerolling = true;
            try
            {
                for (int i = 0; i < potions.Count; i++)
                    for (int rolls = 0; potions[i].Rarity == PotionRarity.Common && rolls < MaxRolls; rolls++)
                        potions[i] = PotionFactory.CreateRandomPotionsOutOfCombat(player, 1, rng, blacklist).First();
            }
            finally
            {
                _rerolling = false;
            }
            __result = potions;
        }
    }
}
