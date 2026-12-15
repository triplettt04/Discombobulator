using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// While you have an upgraded Pael's Claw, Goopy cards permanently gain 2 Block when played instead of 1.
/// Goopy's card text reads a "Gain" value this file supplies (mod enchantments.json override).
/// </summary>
public class PaelsClawUpgrade : UpgradedFlagUpgrade<PaelsClaw>
{
    public const string GainKey = "Gain";
    private const int UpgradedGain = 2;

    /// <summary> Block a Goopy card gains per play for its owner: 2 with an upgraded Pael's Claw, else 1. </summary>
    public static int Gain(EnchantmentModel goopy)
    {
        if (goopy.IsCanonical || !goopy.HasCard)
            return 1;
        var owner = goopy.Card.Owner;
        return owner?.Relics.Any(r => r is PaelsClaw && IsUpgraded(r)) == true ? UpgradedGain : 1;
    }

    [HarmonyPatch(typeof(Goopy), nameof(Goopy.AfterCardPlayed))]
    private static class GainPatch
    {
        /// <summary> The base adds 1 to the card and its Deck version; this adds the rest. </summary>
        private static void Postfix(Goopy __instance, CardPlay cardPlay)
        {
            if (!__instance.HasCard || cardPlay.Card != __instance.Card)
                return;
            int extra = Gain(__instance) - 1;
            if (extra <= 0)
                return;
            __instance.Amount += extra;
            if (__instance.Card.DeckVersion?.Enchantment is { } deckEnchantment)
                deckEnchantment.Amount += extra;
        }
    }

    [HarmonyPatch(typeof(EnchantmentModel), nameof(EnchantmentModel.DynamicExtraCardText), MethodType.Getter)]
    private static class TextPatch
    {
        private static void Postfix(EnchantmentModel __instance, LocString? __result)
        {
            if (__instance is Goopy && __result != null)
                __result.Add(GainKey, Gain(__instance));
        }
    }
}
