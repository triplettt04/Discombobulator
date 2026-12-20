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

    public static LocString NoSlottableRelicsText => new("rest_site_ui", "OPTION_SLOT_RELIC.descriptionDisabled");

    public static string ModIconPath => "ui/rest_site/option_slot_relic.png".ImagePath();
    public override IEnumerable<string> AssetPaths => [ModIconPath];

    public override bool IsEnabled => SlottedRelicCatalog.HasSlottableRelic(Owner);
    
    public override async Task<bool> OnSelect()
    {
        if (!await SlotRelicScreen.Choose(Owner))
            return false;

        SlottedRelicRestSiteSingleton.MarkJustSlotted(Owner);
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
        JustSlotted.Clear();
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
