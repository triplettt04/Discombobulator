using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch(typeof(OrbModel))]
public static class SlottedRelicLocPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(OrbModel.Title), MethodType.Getter)]
    public static bool Title(OrbModel __instance, ref LocString __result)
    {
        if (__instance is not DiscombobulatorSlottedRelic slotted)
            return true;
        __result = new LocString(DiscombobulatorSlottedRelic.LocTable, __instance.Id.Entry + ".title");
        if (slotted.UpgradeLevel > 0)
            __result = RelicUpgradeTitlePatch.Upgraded(__result);
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(OrbModel.Description), MethodType.Getter)]
    public static bool Description(OrbModel __instance, ref LocString __result)
    {
        if (__instance is not DiscombobulatorSlottedRelic)
            return true;
        __result = new LocString(DiscombobulatorSlottedRelic.LocTable, __instance.Id.Entry + ".description");
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(OrbModel.HasSmartDescription), MethodType.Getter)]
    public static bool HasSmartDescription(OrbModel __instance, ref bool __result)
    {
        if (__instance is not DiscombobulatorSlottedRelic)
            return true;
        __result = LocString.Exists(DiscombobulatorSlottedRelic.LocTable, __instance.SmartDescriptionLocKey);
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(OrbModel.SmartDescription), MethodType.Getter)]
    public static bool SmartDescription(OrbModel __instance, ref LocString __result)
    {
        if (__instance is not DiscombobulatorSlottedRelic)
            return true;
        __result = __instance.HasSmartDescription
            ? new LocString(DiscombobulatorSlottedRelic.LocTable, __instance.SmartDescriptionLocKey)
            : __instance.Description;
        return false;
    }
}