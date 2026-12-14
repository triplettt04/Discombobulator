using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Can Lift 4 times instead of 3. </summary>
public class GiryaUpgrade : CustomRelicUpgrade<Girya>
{
    public const string LiftsKey = "Lifts";
    private const int BaseLifts = Girya.maxLifts;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(LiftsKey, BaseLifts)];

    protected override void Apply(Girya relic, int newLevel) => relic.DynamicVars[LiftsKey].UpgradeValueBy(1);

    public static int MaxLifts(Girya relic) => IntValue(relic, LiftsKey, BaseLifts);

    private static readonly Func<RestSiteOption, Player> OptionOwner = AccessTools.MethodDelegate<Func<RestSiteOption, Player>>(
        AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner"));

    public static int MaxLiftsForOption(LiftRestSiteOption option) =>
        OptionOwner(option).GetRelic<Girya>() is { } relic ? MaxLifts(relic) : BaseLifts;

    /// <summary> Replaces the hardcoded 3 in the Lift option's availability and its "lifts left" text. </summary>
    [HarmonyPatch]
    internal static class Patch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(Girya), nameof(Girya.TryModifyRestSiteOptions)),
            AccessTools.PropertyGetter(typeof(LiftRestSiteOption), nameof(LiftRestSiteOption.Description)),
        ];

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
            UpgradePatching.ReplaceConstants(instructions, __originalMethod,
                (BaseLifts, AccessTools.Method(typeof(GiryaUpgrade),
                    __originalMethod.DeclaringType == typeof(Girya) ? nameof(MaxLifts) : nameof(MaxLiftsForOption))));
    }
}
