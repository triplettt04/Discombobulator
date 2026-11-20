using System.Reflection;
using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Commands;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch]
static class RerollDescriptionPatch
{
    static MethodBase TargetMethod()
    {
        var previewType =
            AccessTools.Inner(typeof(CardModel), "DescriptionPreviewType")
            ?? throw new TypeLoadException("DescriptionPreviewType not found");

        return AccessTools.Method(
            typeof(CardModel),
            nameof(CardModel.GetDescriptionForPile),
            new[] { typeof(PileType), previewType, typeof(Creature) }
        ) ?? throw new MissingMethodException("Matching GetDescriptionForPile overload not found");
        // (typeof(CardModel), nameof(CardModel.GetDescriptionForPile), [typeof(PileType), AccessTools.TypeByName("CardModel.DescriptionPreviewType"), typeof(Creature)] 
    }
    
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref string __result)
    {
        CardRarity rarity;
        CardType type;

        if (__instance.GetModifier<RerollModifier>() is { } rerollModifier)
        {
            rarity = rerollModifier.Rarity;
            type = rerollModifier.Type;
        }
        // Canonical cards (e.g. transform previews) can't carry the modifier; fall back to the var's defaults.
        else if (__instance.DynamicVars.TryGetValue(RerollVar.Key, out DynamicVar? dynVar) && dynVar is RerollVar rerollVar)
        {
            rarity = rerollVar.Rarity;
            type = rerollVar.Type;
        }
        else
            return;

        LocString rerollText = new LocString("card_keywords", "REROLLED_CARD");
        rerollText.Add(new IfUpgradedVar(__instance.IsUpgraded ? UpgradeDisplay.Upgraded : UpgradeDisplay.Normal));
        rerollText.Add("Rarity", rarity.ToString());
        rerollText.Add("Type", type.ToString());

        __result = string.Join("\n", __result, rerollText.GetFormattedText());
    }
}