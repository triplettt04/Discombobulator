using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Every 8th Attack deals double damage, instead of every 10th. </summary>
public class PenNibUpgrade : CustomRelicUpgrade<PenNib>
{
    public const string AttacksKey = "Attacks";
    private const int BaseAttacks = 10;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(AttacksKey, BaseAttacks)];

    private static readonly Lazy<Action<PenNib, int>?> SetAttacksPlayed = UpgradePatching.Bind(
        "PenNib.AttacksPlayed setter", () => AccessTools.MethodDelegate<Action<PenNib, int>>(
            AccessTools.PropertySetter(typeof(PenNib), nameof(PenNib.AttacksPlayed))));

    protected override void Apply(PenNib relic, int newLevel)
    {
        relic.DynamicVars[AttacksKey].UpgradeValueBy(-2);
        SetAttacksPlayed.Value?.Invoke(relic, Math.Min(relic.AttacksPlayed, LastBeforeThreshold(relic)));
    }

    public static int Threshold(PenNib relic) => IntValue(relic, AttacksKey, BaseAttacks);

    public static int LastBeforeThreshold(PenNib relic) => Threshold(relic) - 1;

    /// <summary> Replaces the hardcoded 10 (threshold) and 9 (the attack before it). </summary>
    [HarmonyPatch]
    internal static class Patch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.PropertyGetter(typeof(PenNib), nameof(PenNib.DisplayAmount)),
            AccessTools.PropertySetter(typeof(PenNib), nameof(PenNib.AttacksPlayed)),
            AccessTools.Method(typeof(PenNib), "UpdateDisplay"),
            AccessTools.Method(typeof(PenNib), nameof(PenNib.ModifyDamageMultiplicative)),
        ];

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
            UpgradePatching.ReplaceConstants(instructions, __originalMethod,
                __originalMethod.Name == "get_DisplayAmount" ? 2 : 1,
                (BaseAttacks, AccessTools.Method(typeof(PenNibUpgrade), nameof(Threshold))),
                (BaseAttacks - 1, AccessTools.Method(typeof(PenNibUpgrade), nameof(LastBeforeThreshold))));
    }
}
