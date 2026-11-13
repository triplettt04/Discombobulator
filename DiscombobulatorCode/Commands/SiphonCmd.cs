using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class SiphonCmd
{
    private static TaskCompletionSource<List<DiscombobulatorSlottedRelic>>? _selection;
    private static List<DiscombobulatorSlottedRelic> _slottedRelics = [];
    private static int _count;
    
    public static async Task Siphon(
        decimal amount,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source
    )
    // Possible to add a target to the siphon command
    {
        if (player.PlayerCombatState == null)
            return;
        
        //Look at the slotted relics available that have CurrentCooldown=0
        var slottedRelics = player.PlayerCombatState.OrbQueue.Orbs
            .OfType<DiscombobulatorSlottedRelic>()
            .Where(r => r.CurrentCooldown == 0)
            .ToList();

        if (slottedRelics.Count == 0)
        {
            //TODO: Show a thinking state that there are no available relics to siphon
            return;
        }

        var orbManager = NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager;
        if (orbManager == null)
            return;
        
        //Start a new task to select the relics
        _selection = new TaskCompletionSource<List<DiscombobulatorSlottedRelic>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _slottedRelics = [];
        _count = (int) amount;

        List<NOrb> orbs = Traverse.Create(orbManager).Field<List<NOrb>>("_orbs").Value;

        foreach (var s in slottedRelics)
        {
            NOrb? nOrb = orbs.FirstOrDefault(o => o.Model == s);
            //orbManager._orbs.FirstOrDefault(o => o.Model == s);
            if (nOrb != null)
            {
                //nOrb.GetNode<Sprite2D>("glow").Visible = true;
                //nOrb._outline.Visible = true;
                Traverse.Create(nOrb).Field("_outline").Property("Visible").SetValue(true);
            }
        }

        try
        {
            var selection = await _selection.Task;
            //var slottedRelic = slottedRelics.First();
            
            //Perform the Siphon command on the chosen ones
            foreach(var slottedRelic in selection)
                await slottedRelic.Siphon(choiceContext);
        }
        finally
        {
            foreach (var s in slottedRelics)
            {
                NOrb? nOrb = orbs.FirstOrDefault(o => o.Model == s);
                if (nOrb != null)
                {
                    //nOrb.GetNode<Sprite2D>("glow").Visible = true;
                    //nOrb._outline.Visible = false;
                    Traverse.Create(nOrb).Field("_outline").Property("Visible").SetValue(false);
                }
            }
        }
    }

    public static void SelectedRelic(DiscombobulatorSlottedRelic slottedRelic)
    {
        Log.Info("Clicked on " + slottedRelic.Id);
        _slottedRelics.Add(slottedRelic);
        if(_slottedRelics.Count == _count)
            _selection?.SetResult(_slottedRelics);
    }
}