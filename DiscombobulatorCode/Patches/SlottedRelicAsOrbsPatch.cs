using System.Reflection;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Orbs;

namespace Discombobulator.DiscombobulatorCode.Patches;

[HarmonyPatch]
public static class SlottedRelicEvokePatch
{
    static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(OrbCmd), "Evoke")
               ?? throw new MissingMethodException(typeof(OrbCmd).FullName, "Evoke");
    }
    //Prefix to Evoke, which will adjust the orb evoked to an actual orb
    [HarmonyPrefix]
    public static void Prefix(ref PlayerChoiceContext choiceContext,
        Player player,
        ref OrbModel evokedOrb,
        ref bool dequeue
        )
    {
        if (!(evokedOrb is DiscombobulatorSlottedRelic))
        {
            return;
        }
            
        var orbQueue = player.PlayerCombatState.OrbQueue;
        var trueOrbQueue = orbQueue.Orbs.Where(o => !(o is DiscombobulatorSlottedRelic));
        if (trueOrbQueue.Count() == 0)
        {
            dequeue = false; //There is no real orb to evoke
            return;
        }
        
        if(evokedOrb == orbQueue.Orbs.First())
            evokedOrb = trueOrbQueue.First();
        else if(evokedOrb == orbQueue.Orbs.Last())
            evokedOrb = trueOrbQueue.Last();
        else
        {
            throw new Exception("Evoking an orb that isn't first/last isn't supported yet.");
        }
    }
}

[HarmonyPatch(typeof(NOrb), nameof(NOrb.UpdateVisuals))]
public static class SlottedRelicVisualPatch
{
    [HarmonyPostfix]
    public static void Postfix(NOrb __instance)
    {
        if (__instance.Model is DiscombobulatorSlottedRelic)
        {
            Traverse.Create(__instance)
                .Field("_passiveLabel")
                .Property("Visible")
                .SetValue(true);

            Traverse.Create(__instance)
                .Field("_evokeLabel")
                .Property("Visible")
                .SetValue(true);

            SlottedRelicSelect.OnOrbVisualsUpdated(__instance);
        }
    }
}

[HarmonyPatch(typeof(OrbModel), nameof(OrbModel.HoverTips), MethodType.Getter)]
public static class SlottedRelicCooldownTipPatch
{
    [HarmonyPostfix]
    public static void Postfix(OrbModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        if (__instance is DiscombobulatorSlottedRelic slottedRelic)
            __result = __result.Append(slottedRelic.CooldownHoverTip);
    }
}

//  Add patch for channel if slots are completely filled by slotted relics