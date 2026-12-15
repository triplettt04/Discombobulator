using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// Up to 12 Block persists instead of 10. The base relic hardcodes its 10, so the patch makes it read its Block var.
/// </summary>
public class SturdyClampUpgrade : VarChangeUpgrade<SturdyClamp>
{
    private const int BaseBlock = 10;

    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 2)];

    public static int MaxBlock(SturdyClamp relic) => relic.DynamicVars.Block.IntValue;

    [HarmonyPatch]
    private static class KeptBlockPatch
    {
        private static MethodBase TargetMethod() => UpgradePatching.AsyncMoveNext(
            AccessTools.Method(typeof(SturdyClamp), nameof(SturdyClamp.AfterPreventingBlockClear)));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
            UpgradePatching.ReplaceConstants(instructions, __originalMethod,
                (BaseBlock, AccessTools.Method(typeof(SturdyClampUpgrade), nameof(MaxBlock))));
    }
}
