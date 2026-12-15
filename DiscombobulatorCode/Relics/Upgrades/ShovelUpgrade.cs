using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Digging obtains an Upgraded Relic (when that relic has an upgrade). </summary>
public class ShovelUpgrade : UpgradedFlagUpgrade<Shovel>
{
    private static readonly Func<RestSiteOption, Player> OptionOwner = AccessTools.MethodDelegate<Func<RestSiteOption, Player>>(
        AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner"));

    /// <summary> Same as the base Dig, with the relic upgraded before it's obtained. </summary>
    private static async Task<bool> Dig(Player owner)
    {
        var relic = RelicFactory.PullNextRelicForRewardFromFront(owner).ToMutable();
        UpgradedRewards.UpgradeUnowned(relic);
        await RelicCmd.Obtain(relic, owner);
        return true;
    }

    [HarmonyPatch(typeof(DigRestSiteOption), nameof(DigRestSiteOption.OnSelect))]
    internal static class Patch
    {
        private static bool Prefix(DigRestSiteOption __instance, ref Task<bool> __result)
        {
            Player owner = OptionOwner(__instance);
            if (owner.GetRelic<Shovel>() is not { } shovel || !IsUpgraded(shovel))
                return true;
            __result = Dig(owner);
            return false;
        }
    }
}
