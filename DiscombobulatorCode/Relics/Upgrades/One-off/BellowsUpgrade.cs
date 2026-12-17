using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> The first 2 Hands you draw each combat are Upgraded instead of the first. </summary>
public class BellowsUpgrade : CustomRelicUpgrade<Bellows>
{
    public const string HandsKey = "Hands";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(HandsKey, 1)];

    protected override void Apply(Bellows relic, int newLevel) => relic.DynamicVars[HandsKey].UpgradeValueBy(1);

    public static int Hands(Bellows relic) => IntValue(relic, HandsKey, 1);

    /// <summary> <c>TurnNumber &gt; 1</c> → <c>TurnNumber &gt; Hands</c>. </summary>
    [HarmonyPatch(typeof(Bellows), nameof(Bellows.AfterPlayerTurnStart))]
    internal static class Patch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
            UpgradePatching.ReplaceConstantAfterCall(instructions, original, 1,
                AccessTools.PropertyGetter(typeof(PlayerCombatState), nameof(PlayerCombatState.TurnNumber)), 1,
                AccessTools.Method(typeof(BellowsUpgrade), nameof(Hands)));
    }
}
