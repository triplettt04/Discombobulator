using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Lowers a Retained card's cost by 2 instead of 1. </summary>
public class BookmarkUpgrade : CustomRelicUpgrade<Bookmark>
{
    public const string CostKey = "Cost";
    private const int BaseCost = 1;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(CostKey, BaseCost)];

    protected override void Apply(Bookmark relic, int newLevel) => relic.DynamicVars[CostKey].UpgradeValueBy(1);

    public static int CostChange(Bookmark relic) => -IntValue(relic, CostKey, BaseCost);

    /// <summary> Replaces the hardcoded -1 cost change. </summary>
    [HarmonyPatch(typeof(Bookmark), nameof(Bookmark.AfterFlush))]
    internal static class Patch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
            UpgradePatching.ReplaceConstants(instructions, __originalMethod, 1,
                (-BaseCost, AccessTools.Method(typeof(BookmarkUpgrade), nameof(CostChange))));
    }
}
