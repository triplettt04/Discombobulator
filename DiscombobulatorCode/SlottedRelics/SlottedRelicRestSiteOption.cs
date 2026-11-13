using System.Reflection;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public class SlottedRelicRestSiteOption(Player owner) : RestSiteOption(owner)
{
    private static readonly FieldInfo ChoicesScreenField =
        typeof(NRestSiteRoom).GetField("_choicesScreen", BindingFlags.NonPublic | BindingFlags.Instance)!;

    public override string OptionId => "SLOT_RELIC";

    public override LocString Description =>
        new LocString("rest_site_ui", "OPTION_" + OptionId + ".description");

    public override bool IsEnabled => true;

    public override IEnumerable<string> AssetPaths => Array.Empty<string>();

    public override async Task<bool> OnSelect()
    {
        var slottedRelics = SlottedRelicsSpire.SlottedRelics[Owner];
        var availableRelics = Owner.Relics.Where(r => r.Status != RelicStatus.Disabled);
        
        //User selects relic from list, or a custom UI
        
        //They choose a slot (free or full) and confirm their choice
        //Get the relic they chose and (nullable) relic they swapped
        //Insert the new one where the old one was, or if null then just insert
        return true;
    }

    private void AvailableRelics(List<RelicModel> relics)
    {
        List<NRelic> showRelics = [];

        foreach (var relic in relics)
        {
            var nRelic = NRelic.Create(relic, NRelic.IconSize.Small);
            if(nRelic != null)
                showRelics.Add(nRelic);
        }
    }
}

public class SlottedRelicRestSiteSingleton() : CustomSingletonModel(HookType.Run)
{
    private bool CanContinue(Player player)
    {
        if (player != LocalContext.GetMe(player.RunState.Players))
            return false;
        
        var slottedRelics = SlottedRelicsSpire.SlottedRelics[player];
        if (player.Character.Id.Entry != ModelDb.GetId<Character.Discombobulator>().Entry || slottedRelics == null)
            return false;
        
        return true;
    }
    
    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (!CanContinue(player))
            return false;
        
        options.Add(new SlottedRelicRestSiteOption(player));
        return true;
    }

    public override bool ShouldDisableRemainingRestSiteOptions(Player player)
    {
        if (!CanContinue(player))
            return true;
        return false;
    }
}