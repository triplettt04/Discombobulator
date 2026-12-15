using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> The Potions that fill your empty slots are never Common. </summary>
public class DelicateFrondUpgrade : UpgradedFlagUpgrade<DelicateFrond>
{
    private const int MaxRolls = 100;

    /// <summary> Same as the base hook, rolling again whenever it rolls a Common potion. </summary>
    private static async Task Fill(DelicateFrond relic)
    {
        var owner = relic.Owner;
        relic.Flash();
        while (owner.HasOpenPotionSlots)
        {
            PotionModel potion;
            int rolls = 0;
            do
                potion = PotionFactory.CreateRandomPotionOutOfCombat(owner, owner.PlayerRng.NonCombatGeneration);
            while (potion.Rarity == PotionRarity.Common && ++rolls < MaxRolls);

            if (!(await PotionCmd.TryToProcure(potion.ToMutable(), owner)).success)
                break;
        }
    }

    [HarmonyPatch(typeof(DelicateFrond), nameof(DelicateFrond.BeforeCombatStart))]
    internal static class Patch
    {
        private static bool Prefix(DelicateFrond __instance, ref Task __result)
        {
            if (!IsUpgraded(__instance))
                return true;
            __result = Fill(__instance);
            return false;
        }
    }
}
