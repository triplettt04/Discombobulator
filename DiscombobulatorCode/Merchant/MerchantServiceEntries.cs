using BaseLib.Utils;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Upgrades;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Merchant;

public class MerchantServiceSpire
{
    public static readonly SavedSpireField<Player, int> RelicUpgradesBought = new(() => 0, "DISCOMBOBULATOR-MERCHANT_RELIC_UPGRADES");
    public static readonly SavedSpireField<Player, int> SlottedUpgradesBought = new(() => 0, "DISCOMBOBULATOR-MERCHANT_SLOTTED_UPGRADES");
}

/// <summary>
/// A once-per-shop merchant service, shown as a coin above the merchant (see <see cref="NMerchantServiceSlot"/>).
/// Like Card Removal it stays after use, crossed out. It is also crossed out while there's nothing to use it on.
/// </summary>
public abstract class MerchantServiceEntry(Player player) : MerchantEntry(player)
{
    protected const string LocTable = "merchant_room";

    public bool Used { get; private set; }

    /// <summary> Whether the player can back out of the service's relic pick. </summary>
    protected bool IsCancelable { get; private set; } = true;

    /// <summary> Whether there's anything to use the service on right now. </summary>
    public abstract bool IsAvailable { get; }

    public override bool IsStocked => !Used && IsAvailable;

    /// <summary> Image name prefix in images/ui/merchant (frames _00, _01, _04 and _05). </summary>
    public abstract string ImageName { get; }

    protected abstract string LocKey { get; }

    /// <summary> Fixed name for this service in run analytics (service:&lt;key&gt;). Never change it once released. </summary>
    public abstract string AnalyticsKey { get; }

    /// <summary> How much the price goes up for the rest of the run after each purchase. </summary>
    public abstract int PriceIncrease { get; }

    public LocString Title => new(LocTable, LocKey + ".title");

    public LocString Description
    {
        get
        {
            var description = new LocString(LocTable, LocKey + (IsAvailable || Used ? ".description" : ".unavailable"));
            description.Add("Amount", PriceIncrease);
            return description;
        }
    }

    /// <summary> Like <see cref="MerchantCardRemovalEntry.SetPurchaseUncancelable"/>, for Lord's Parasol. </summary>
    public void SetPurchaseUncancelable() => IsCancelable = false;

    /// <summary> Performs the service. Return false if the player backed out (no gold is spent). </summary>
    protected abstract Task<bool> Perform();

    protected override async Task<(bool, int)> OnTryPurchaseInternal(MerchantInventory? inventory, bool ignoreCost)
    {
        if (!IsStocked)
            return (false, 0);

        int goldToSpend = ignoreCost ? 0 : Cost;
        if (!await Perform())
            return (false, 0);

        if (!ignoreCost)
            await PlayerCmd.LoseGold(goldToSpend, _player, GoldLossType.Spent);
        Used = true;
        Analytics.ModAnalytics.ServiceUsed(_player, AnalyticsKey, goldToSpend);
        return (true, goldToSpend);
    }

    protected override void ClearAfterPurchase()
    {
    }

    protected override void RestockAfterPurchase(MerchantInventory? inventory)
    {
    }

    /// <summary>
    /// Shows <paramref name="showLocal"/> to the purchasing player and syncs the picked index to everyone else,
    /// like <see cref="SlottedRelicRestSiteOption"/>.
    /// </summary>
    protected async Task<int?> ChooseIndex(Func<Task<int?>> showLocal)
    {
        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(_player);

        if (LocalContext.IsMe(_player) && RunManager.Instance.NetService.Type != NetGameType.Replay)
        {
            int? index = null;
            try
            {
                index = await showLocal();
            }
            catch (Exception e)
            {
                Log.Error($"{GetType().Name}: relic pick failed: " + e);
            }
            synchronizer.SyncLocalChoice(_player, choiceId, PlayerChoiceResult.FromIndex(index));
            return index;
        }

        return (await synchronizer.WaitForRemoteChoice(_player, choiceId)).AsIndexOrNull();
    }

    /// <summary>
    /// The pick screen's entry for upgrading <paramref name="current"/> into <paramref name="upgraded"/> (a display
    /// copy). The grid and the preview's right side show the upgraded tips, with the changes in green and the
    /// upgrade's one-time effect as the normal description's last line. A slotted relic's effect waits until it's unslotted.
    /// </summary>
    protected RelicPickOption UpgradeOption(RelicModel current, RelicModel upgraded, bool slotted)
    {
        string? effectLine = null;
        if (RelicUpgradeRegistry.For(current.Id) is { } upgrade)
        {
            if (upgrade.UpgradeEffectText(current) is { } effect)
            {
                var line = new LocString("static_hover_tips",
                    "DISCOMBOBULATOR-UPGRADE_EFFECT" + (slotted ? ".lineSlotted" : ".line"));
                line.Add("Effect", effect.GetFormattedText());
                effectLine = line.GetFormattedText();
            }
            upgrade.ApplyEffectToPreview(upgraded);
        }

        var relicTip = UpgradePreviewText.Highlight(current.HoverTip, upgraded.HoverTip, effectLine);
        IHoverTip currentTip = current.HoverTip;
        if (SlottedRelicCatalog.CanSlot(_player) &&
            SlottedRelicTips.Section(current) is { } before && SlottedRelicTips.Section(upgraded) is { } after)
        {
            currentTip = SlottedRelicTips.Merge(currentTip, before);
            relicTip = SlottedRelicTips.Merge(relicTip, UpgradePreviewText.Highlight(before, after));
        }
        return new RelicPickOption(current, [relicTip], [currentTip], [relicTip]);
    }

    /// <summary> A fresh copy of the relic at the given upgrade level, for display. </summary>
    protected RelicModel RelicAtLevel(ModelId relicId, int level)
    {
        var relic = SlottedRelicCatalog.RelicForDisplay(_player, relicId);
        RelicUpgrades.SetLevel(relic, level);
        SlottedRelicsSpire.AppliedUpgradeEffects[relic] = SlottedRelicUpgrades.AppliedEffects(_player, relicId);
        return relic;
    }
}

/// <summary> Adds a relic slot for the rest of the run. </summary>
public sealed class RelicSlotEntry : MerchantServiceEntry
{
    public RelicSlotEntry(Player player) : base(player) => CalcCost();

    private static int BaseCost => AscensionHelper.GetValueIfAscension(AscensionLevel.Inflation, 75, 50);

    public override int PriceIncrease => AscensionHelper.GetValueIfAscension(AscensionLevel.Inflation, 50, 25);

    public override string ImageName => "relic_slot";
    public override string AnalyticsKey => "relic_slot";

    protected override string LocKey => "DISCOMBOBULATOR-RELIC_SLOT_SERVICE";

    public override bool IsAvailable =>
        SlottedRelicCatalog.CanSlot(_player) && SlottedRelicCatalog.SlotCount(_player) < SlottedRelicCatalog.MaxSlotCount;

    public override void CalcCost() =>
        _cost = BaseCost + PriceIncrease * SlottedRelicsSpire.ExtraSlots[_player];

    protected override Task<bool> Perform()
    {
        SlottedRelicsSpire.ExtraSlots[_player]++;
        return Task.FromResult(true);
    }
}

/// <summary> Upgrades a relic in the inventory (its level carries over to its slotted form). </summary>
public sealed class RelicUpgradeEntry : MerchantServiceEntry
{
    public RelicUpgradeEntry(Player player) : base(player) => CalcCost();

    private static int BaseCost => AscensionHelper.GetValueIfAscension(AscensionLevel.Inflation, 75, 50);

    public override int PriceIncrease => AscensionHelper.GetValueIfAscension(AscensionLevel.Inflation, 50, 25);

    public override string ImageName => "upgrade_relic";
    public override string AnalyticsKey => "upgrade_relic";

    protected override string LocKey => "DISCOMBOBULATOR-RELIC_UPGRADE_SERVICE";

    public override bool IsAvailable => Candidates(_player).Any();

    public override void CalcCost() =>
        _cost = BaseCost + PriceIncrease * MerchantServiceSpire.RelicUpgradesBought[_player];

    /// <summary>
    /// Relics that can still be upgraded. One whose relic form doesn't change only counts if the player can slot it,
    /// since then the upgrade still shows up in its slotted form.
    /// </summary>
    public static IEnumerable<RelicModel> Candidates(Player player) =>
        player.Relics.Where(r => RelicUpgrades.CanUpgrade(r) &&
                                 (RelicUpgrades.HasRelicUpgrade(r.Id) ||
                                  (SlottedRelicCatalog.CanSlot(player) && SlottedRelicCatalog.IsSlottable(r))));

    protected override async Task<bool> Perform()
    {
        var candidates = Candidates(_player).ToList();
        int? index = await ChooseIndex(() => RelicPickScreen.Show(
            candidates.Select(Option).ToList(),
            new LocString(LocTable, "DISCOMBOBULATOR-RELIC_UPGRADE_SERVICE.prompt"),
            cancelable: IsCancelable));

        if (index is not { } i || i < 0 || i >= candidates.Count)
            return false;

        var relic = candidates[i];
        if (!RelicUpgrades.Upgrade(relic, source: Analytics.ModAnalytics.UpgradeSource.Merchant))
            return false;

        MerchantServiceSpire.RelicUpgradesBought[_player]++;
        RelicUpgradeVfx.PlayInventory(relic);
        await RelicUpgrades.RunUpgradeEffects(relic);
        return true;
    }

    private RelicPickOption Option(RelicModel relic) =>
        UpgradeOption(relic, RelicUpgrades.UpgradedCopyForDisplay(relic), slotted: false);
}

/// <summary> Upgrades a slotted relic. </summary>
public sealed class SlottedRelicUpgradeEntry : MerchantServiceEntry
{
    public SlottedRelicUpgradeEntry(Player player) : base(player) => CalcCost();

    private static int BaseCost => AscensionHelper.GetValueIfAscension(AscensionLevel.Inflation, 50, 25);

    public override int PriceIncrease => AscensionHelper.GetValueIfAscension(AscensionLevel.Inflation, 50, 25);

    public override string ImageName => "upgrade_slotted_relic";
    public override string AnalyticsKey => "upgrade_slotted_relic";

    protected override string LocKey => "DISCOMBOBULATOR-SLOTTED_UPGRADE_SERVICE";

    public override bool IsAvailable => Candidates(_player).Any();

    public override void CalcCost() =>
        _cost = BaseCost + PriceIncrease * MerchantServiceSpire.SlottedUpgradesBought[_player];

    public static IEnumerable<ModelId> Candidates(Player player) =>
        SlottedRelicCatalog.SlottedIds(player).Where(id => SlottedRelicUpgrades.CanUpgrade(player, id));

    protected override async Task<bool> Perform()
    {
        var candidates = Candidates(_player).ToList();
        int? index = await ChooseIndex(() => RelicPickScreen.Show(
            candidates.Select(Option).ToList(),
            new LocString(LocTable, "DISCOMBOBULATOR-SLOTTED_UPGRADE_SERVICE.prompt"),
            cancelable: IsCancelable));

        if (index is not { } i || i < 0 || i >= candidates.Count)
            return false;

        if (!SlottedRelicUpgrades.Upgrade(_player, candidates[i], Analytics.ModAnalytics.UpgradeSource.Merchant))
            return false;

        MerchantServiceSpire.SlottedUpgradesBought[_player]++;
        RelicUpgradeVfx.PlaySlotted(_player, candidates[i]);
        return true;
    }

    private RelicPickOption Option(ModelId relicId)
    {
        int level = SlottedRelicUpgrades.Level(_player, relicId);
        return UpgradeOption(RelicAtLevel(relicId, level), RelicAtLevel(relicId, level + 1), slotted: true);
    }
}

/// <summary>
/// Adds the services to normal shops (not Blitz or the Fake Merchant). They go in
/// <see cref="MerchantInventory.testEntries"/>, which <see cref="MerchantInventory.AllEntries"/> includes,
/// so they get ids in <see cref="MerchantInventory.Setup"/> and purchases sync in multiplayer like any other entry.
/// </summary>
[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.Setup))]
public static class MerchantServiceInventoryPatch
{
    [HarmonyPrefix]
    public static void Prefix(MerchantInventory __instance)
    {
        if (__instance.CardRemovalEntry == null || __instance.IsBlitzShop ||
            __instance.testEntries.Any(e => e is MerchantServiceEntry))
            return;

        var player = __instance.Player;
        bool canSlot = SlottedRelicCatalog.CanSlot(player);
        if (canSlot)
            __instance.testEntries.Add(new RelicSlotEntry(player));
        if (canSlot || RelicUpgradeEntry.Candidates(player).Any())
            __instance.testEntries.Add(new RelicUpgradeEntry(player));
        if (canSlot)
            __instance.testEntries.Add(new SlottedRelicUpgradeEntry(player));
    }

    public static IEnumerable<MerchantServiceEntry> ServiceEntries(this MerchantInventory inventory) =>
        inventory.testEntries.OfType<MerchantServiceEntry>();
}