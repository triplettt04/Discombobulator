using Discombobulator.DiscombobulatorCode.Relics.Upgrades;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Merchant;

/// <summary>
/// Lord's Parasol also buys the merchant services. They come after everything else (including the card removals), so
/// the relics it just bought can be upgraded. Every player runs this for the relic's owner, and the relic picks sync
/// through <see cref="MerchantServiceEntry"/>, so like the rest of the relic's purchases it sends no purchase message.
/// </summary>
[HarmonyPatch(typeof(LordsParasol), "PurchaseEverythingLocked")]
public static class LordsParasolServicesPatch
{
    /// <summary> Low priority: wraps the task last, so it runs after LordsParasolUpgrade's extra card removal. </summary>
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    public static void Postfix(LordsParasol __instance, MerchantInventory inventory, ref Task __result) =>
        __result = UpgradePatching.Then(__result, () => PurchaseServices(__instance, inventory));

    private static async Task PurchaseServices(LordsParasol relic, MerchantInventory inventory)
    {
        bool ownerIsLocal = LocalContext.IsMe(relic.Owner);
        foreach (var service in inventory.ServiceEntries().ToList())
        {
            if (!RunManager.Instance.IsInProgress)
                return;
            // Checked right before each purchase: an earlier one can make a service available.
            if (!service.IsStocked)
                continue;

            if (ownerIsLocal)
                NMapScreen.Instance?.SetTravelEnabled(enabled: false);
            try
            {
                service.SetPurchaseUncancelable();
                await service.OnTryPurchaseUnsynchronized(inventory, ignoreCost: true);
                await Cmd.Wait(0.25f);
            }
            finally
            {
                if (ownerIsLocal)
                    NMapScreen.Instance?.SetTravelEnabled(enabled: true);
            }
        }
    }
}
