using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Digging obtains an Upgraded Relic (when that relic has an upgrade). </summary>
public class ShovelUpgrade : UpgradedFlagUpgrade<Shovel>
{
    private static readonly Func<RestSiteOption, Player> OptionOwner = AccessTools.MethodDelegate<Func<RestSiteOption, Player>>(
        AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner"));

    /// <summary> Set while an upgraded Shovel's Dig runs; holds whether the dug relic was upgraded yet. </summary>
    private static readonly HookScope<StrongBox<bool>> Digging = new();

    [HarmonyPatch(typeof(DigRestSiteOption), nameof(DigRestSiteOption.OnSelect))]
    internal static class DigPatch
    {
        private static void Prefix(DigRestSiteOption __instance, out StrongBox<bool>? __state) =>
            __state = OptionOwner(__instance).GetRelic<Shovel>() is { } shovel && IsUpgraded(shovel)
                ? Digging.Enter(new StrongBox<bool>(false))
                : Digging.Current;

        private static void Finalizer(StrongBox<bool>? __state) => Digging.Exit(__state);
    }

    /// <summary> Upgrades the first relic the Dig obtains, before it's obtained. </summary>
    [HarmonyPatch(typeof(RelicCmd), nameof(RelicCmd.Obtain), typeof(RelicModel), typeof(Player), typeof(int))]
    internal static class ObtainPatch
    {
        private static void Prefix(RelicModel relic)
        {
            if (Digging.Current is not { Value: false } upgraded)
                return;
            upgraded.Value = true;
            UpgradedRewards.UpgradeUnowned(relic);
        }
    }
}
