using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public class SlottedRelicMerchantSpire
{
    public static readonly SavedSpireField<Player, int> PurchaseCount = new(() => 0, "DISCOMBOBULATOR-MERCHANT_PURCHASE_COUNT");
    public static readonly SavedSpireField<Player, int> FreePurchases = new(() => 0, "DISCOMBOBULATOR-MERCHANT_FREE_PURCHASES");
}

public class SlottedRelicMerchantSingleton() : CustomSingletonModel(HookType.Run)
{
    public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)
    {
        return SlottedRelicMerchantSpire.FreePurchases[player] > 0 ? 0 : cost;
    }

    public override Task AfterItemPurchased(Player player, MerchantEntry itemPurchased, int goldSpent)
    {
        SlottedRelicMerchantSpire.PurchaseCount[player]++;
        if (player.RunState.CurrentRoom is MerchantRoom && SlottedRelicMerchantSpire.FreePurchases[player] > 0)
            SlottedRelicMerchantSpire.FreePurchases[player]--;
        return Task.CompletedTask;
    }
}
