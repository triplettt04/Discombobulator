using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> The Potions that fill your empty slots are never Common. </summary>
public class DelicateFrondUpgrade : UpgradedFlagUpgrade<DelicateFrond>
{
    private const int MaxRolls = 100;

    /// <summary> Set while an upgraded Delicate Frond's hook runs. </summary>
    private static readonly HookScope<DelicateFrond> Filling = new();

    [HarmonyPatch(typeof(DelicateFrond), nameof(DelicateFrond.BeforeCombatStart))]
    internal static class HookPatch
    {
        private static void Prefix(DelicateFrond __instance, out DelicateFrond? __state) =>
            __state = IsUpgraded(__instance) ? Filling.Enter(__instance) : Filling.Current;

        private static void Finalizer(DelicateFrond? __state) => Filling.Exit(__state);
    }

    /// <summary> While filling, rolls again whenever the base hook's roll comes out Common. </summary>
    [HarmonyPatch(typeof(PotionFactory), nameof(PotionFactory.CreateRandomPotionOutOfCombat))]
    internal static class RollPatch
    {
        private static void Postfix(Player player, Rng rng, IEnumerable<PotionModel>? blacklist, ref PotionModel __result)
        {
            if (Filling.Current is not { } frond || player != frond.Owner)
                return;
            for (int rolls = 0; __result.Rarity == PotionRarity.Common && rolls < MaxRolls; rolls++)
                __result = PotionFactory.CreateRandomPotionsOutOfCombat(player, 1, rng, blacklist).First();
        }
    }
}
