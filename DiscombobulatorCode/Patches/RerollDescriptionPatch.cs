using System.Reflection;
using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Vars;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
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
    }
    
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, object[] __args, ref string __result)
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
        rerollText.Add(new IfUpgradedVar(RerollUpgradeDisplay(__instance, __args[1])));
        rerollText.Add("Rarity", rarity.ToString());
        rerollText.Add("Type", type.ToString());

        __result = string.Join("\n", __result, rerollText.GetFormattedText());
    }

    /// <summary> Only show "Upgraded" outside combat. </summary>
    private static UpgradeDisplay RerollUpgradeDisplay(CardModel card, object previewType)
    {
        if (CombatManager.Instance.IsInProgress && (card.Pile?.IsCombatPile ?? true))
            return UpgradeDisplay.Normal;

        if (previewType.ToString() == "Upgrade")
            return UpgradeDisplay.UpgradePreview;

        return card.IsUpgraded ? UpgradeDisplay.Upgraded : UpgradeDisplay.Normal;
    }
}