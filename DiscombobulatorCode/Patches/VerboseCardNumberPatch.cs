using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(DynamicVar), nameof(DynamicVar.ToHighlightedString), typeof(bool))]
public class VerboseCardNumberPatch
{
    [HarmonyPostfix]
    public static void Postfix(DynamicVar __instance, ref string __result)
    {
        if (!DiscombobulatorConfig.ShowValueBreakdown)
            return;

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