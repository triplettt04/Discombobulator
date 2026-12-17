using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Card rewards get Glam 2 (Replay twice) instead of Glam 1. </summary>
public class GlitterUpgrade : CustomRelicUpgrade<Glitter>
{
    public const string TimesKey = "Times";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(TimesKey, 1)];

    protected override void Apply(Glitter relic, int newLevel) => relic.DynamicVars[TimesKey].UpgradeValueBy(1);

    /// <summary> Raises the Glam this relic just applied to the upgraded amount. </summary>
    [HarmonyPatch(typeof(Glitter), nameof(Glitter.TryModifyCardRewardOptionsLate))]
    internal static class RewardPatch
    {
        private static void Postfix(Glitter __instance, List<CardCreationResult> cardRewards)
        {
            int times = IntValue(__instance, TimesKey, 1);
            if (times <= 1)
                return;
            foreach (CardCreationResult option in cardRewards)
            {
                if (option.ModifyingRelics.Contains(__instance) && option.Card.Enchantment is Glam glam && glam.Amount < times)
                    glam.Amount = times;
            }
        }
    }

    /// <summary>
    /// Glam replays by its "Times" var, which isn't saved, while its Amount is. Keeping Times at least Amount makes
    /// Glam 2 replay twice and survive a reload. Every other Glam has Amount 1, so it's unchanged.
    /// </summary>
    [HarmonyPatch(typeof(EnchantmentModel), nameof(EnchantmentModel.Amount), MethodType.Setter)]
    internal static class GlamAmountPatch
    {
        private static void Postfix(EnchantmentModel __instance, int value)
        {
            if (__instance is Glam && __instance.DynamicVars.TryGetValue(TimesKey, out var times) && times.BaseValue < value)
                times.BaseValue = value;
        }
    }
}
