using BaseLib.Abstracts;
using Discombobulator.DiscombobulatorCode.Extensions;
using HarmonyLib;
using Discombobulator.DiscombobulatorCode.Nodes;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public class SlottedRelicRestSiteOption(Player owner) : RestSiteOption(owner)
{
    public override string OptionId => "SLOT_RELIC";

    public override LocString Description =>
        new LocString("rest_site_ui", "OPTION_" + OptionId + ".description");
    
    public static string ModIconPath => "ui/rest_site/option_slot_relic.png".ImagePath();
    public override IEnumerable<string> AssetPaths => [ModIconPath];
    
    public override bool IsEnabled => true;
    
    public override async Task<bool> OnSelect()
    {
        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(Owner);

        List<int> indexes;
        if (LocalContext.IsMe(Owner) && RunManager.Instance.NetService.Type != NetGameType.Replay)
        {
            SlotRelicChoice? choice = null;
            try
            {
                choice = await SlotRelicScreen.Show(Owner);
            }
            catch (Exception e)
            {
                Log.Error("Slot Relic screen failed: " + e);
            }
            indexes = choice is { } c ? [c.RelicIndex, c.SlotIndex] : [];
            synchronizer.SyncLocalChoice(Owner, choiceId, PlayerChoiceResult.FromIndexes(indexes));
        }
        else
        {
            indexes = (await synchronizer.WaitForRemoteChoice(Owner, choiceId)).AsIndexes();
        }

        if (indexes.Count != 2 || !TrySlot(indexes[0], indexes[1]))
            return false;

        SlottedRelicRestSiteSingleton.MarkJustSlotted(Owner);
        return true;
    }

    /// <summary> Puts the chosen relic's slotted version in the slot, swapping out what was there. </summary>
    private bool TrySlot(int relicIndex, int slotIndex)
    {
        var relics = Owner.Relics.ToList();
        if (relicIndex < 0 || relicIndex >= relics.Count ||
            slotIndex < 0 || slotIndex >= SlottedRelicCatalog.SlotCount(Owner))
        {
            Log.Warn($"Slot Relic: invalid choice relic={relicIndex} slot={slotIndex}");
            return false;
        }

        var relic = relics[relicIndex];
        if (!SlottedRelicCatalog.IsSlottable(relic))
        {
            Log.Warn($"Slot Relic: {relic.Id} can't be slotted");
            return false;
        }

        SlottedRelicCatalog.TakeFromRelics(Owner, relic);

        var ids = SlottedRelicCatalog.SlottedIds(Owner);
        if (slotIndex < ids.Count)
        {
            var replacedId = ids[slotIndex];
            ids[slotIndex] = relic.Id;
            SlottedRelicCatalog.ReturnToRelics(Owner, replacedId);
        }
        else
        {
            ids.Add(relic.Id);
        }

        SlottedRelicsSpire.SlottedRelics[Owner] = ids;
        if (Owner.RunState.CurrentRoom is RestSiteRoom)
            SlottedRelicRestSiteTally.Record(Owner, relic.Id);
        return true;
    }
}

[HarmonyPatch(typeof(RestSiteOption), nameof(RestSiteOption.IconPath), MethodType.Getter)]
public static class SlottedRelicRestSiteIconPatch
{
    [HarmonyPostfix]
    public static void Postfix(RestSiteOption __instance, ref string __result)
    {
        if (__instance is SlottedRelicRestSiteOption)
            __result = SlottedRelicRestSiteOption.ModIconPath;
    }
}

public class SlottedRelicRestSiteSingleton() : CustomSingletonModel(HookType.Run)
{
    private static readonly HashSet<Player> JustSlotted = [];

    public static void MarkJustSlotted(Player player) => JustSlotted.Add(player);

    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (!SlottedRelicCatalog.CanSlot(player))
            return false;

        options.Add(new SlottedRelicRestSiteOption(player));
        return true;
    }
    
    public override bool ShouldDisableRemainingRestSiteOptions(Player player)
    {
        return !JustSlotted.Remove(player);
    }

    public override Task BeforeRoomEntered(AbstractRoom room)
    {
        SlottedRelicCatalog.UnslotAllIfNoAccess();
        return Task.CompletedTask;
    }

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        if (room is not RestSiteRoom || RunManager.Instance.State is not { } runState)
            return Task.CompletedTask;

        foreach (var player in runState.Players)
        {
            if (SlottedRelicCatalog.CanSlot(player))
                SlottedRelicRestSiteTally.RecordSlotted(player);
        }
        return Task.CompletedTask;
    }
}
