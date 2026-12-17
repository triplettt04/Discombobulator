using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary>
/// After buying everything (which already includes the Merchant's card removal), remove one more card from your Deck.
/// </summary>
public class LordsParasolUpgrade : CustomRelicUpgrade<LordsParasol>
{
    public const string RemovalsKey = "Removals";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(RemovalsKey, 0)];

    protected override void Apply(LordsParasol relic, int newLevel) => relic.DynamicVars[RemovalsKey].UpgradeValueBy(1);

    private static async Task RemoveCards(LordsParasol relic, int count)
    {
        bool ownerIsLocal = LocalContext.IsMe(relic.Owner);
        for (int i = 0; i < count && RunManager.Instance.IsInProgress; i++)
        {
            if (ownerIsLocal)
                NMapScreen.Instance?.SetTravelEnabled(enabled: false);
            await MerchantCardRemovalEntry.DoCardRemoval(relic.Owner, isCancelable: false);
            if (ownerIsLocal)
                NMapScreen.Instance?.SetTravelEnabled(enabled: true);
        }
    }

    [HarmonyPatch(typeof(LordsParasol), "PurchaseEverythingLocked")]
    internal static class Patch
    {
        private static void Postfix(LordsParasol __instance, ref Task __result)
        {
            int removals = IntValue(__instance, RemovalsKey, 0);
            if (removals > 0)
                __result = UpgradePatching.Then(__result, () => RemoveCards(__instance, removals));
        }
    }
}
