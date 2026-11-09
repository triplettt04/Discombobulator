using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Extensions;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Combat;

namespace Discombobulator.DiscombobulatorCode;

[HarmonyPatch(typeof(DynamicVar), nameof(DynamicVar.ToHighlightedString), typeof(bool))]
public static class VerboseCardNumberPatch
{
    [HarmonyPostfix]
    public static void Postfix(DynamicVar __instance, ref string __result)
    {
        List<string> supportedTypes = [
            DamageVar.defaultName, 
            CalculatedDamageVar.defaultName, 
            BlockVar.defaultName,
            CalculatedBlockVar.defaultName
        ];
        
        if (!supportedTypes.Contains(__instance.Name))
        {
            return;
        }
            
        string color = "gray";
        int extraDamage = (int) __instance.PreviewValue - __instance.IntValue;
        
        // Need to add something for previewing transfers
        if (extraDamage != 0)
        {
            __result = __result
                       + " [color=" + color + "](" + __instance.IntValue
                       + (extraDamage > 0 ? " + " : " - ")
                       + Math.Abs(extraDamage) + ")[/color]";
        }
    }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForPile), [typeof(PileType), typeof(CardModel.DescriptionPreviewType), typeof(Creature)] )]
public static class RerollDescription
{
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref string __result)
    {
        RerollModifier? rerollModifier = __instance.GetModifier<RerollModifier>();
        if (rerollModifier == null)
            return;
        
        LocString rerollText = new LocString("card_keywords", "REROLLED_CARD");
        rerollText.Add(new IfUpgradedVar(__instance.IsUpgraded ? UpgradeDisplay.Upgraded : UpgradeDisplay.Normal));
        rerollText.Add("Rarity", rerollModifier.Rarity.ToString());
        rerollText.Add("Type", rerollModifier.Type.ToString());

        __result = string.Join("\n", __result, rerollText.GetFormattedText());
    }
}

// [HarmonyPatch(typeof(Player), nameof(Player.PopulateCombatState), [typeof(Rng), typeof(CombatState)])]
// public static class DeckRerollCards
// {
//     [HarmonyPrefix]
// }