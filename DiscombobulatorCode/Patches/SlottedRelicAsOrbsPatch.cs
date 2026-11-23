using System.Reflection;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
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
        
        evokedOrb = evokedOrb == orbQueue.Orbs.Last() && evokedOrb != orbQueue.Orbs.First()
            ? trueOrbQueue.Last()
            : trueOrbQueue.First();
    }
}

[HarmonyPatch]
public static class SlottedRelicChannelPatch
{
    static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(OrbCmd), nameof(OrbCmd.Channel),
                   [typeof(PlayerChoiceContext), typeof(OrbModel), typeof(Player)])
               ?? throw new MissingMethodException(typeof(OrbCmd).FullName, nameof(OrbCmd.Channel));
    }

    [HarmonyPrefix]
    public static bool Prefix(Player player, ref Task __result)
    {
        var orbQueue = player.PlayerCombatState?.OrbQueue;
        if (orbQueue == null || orbQueue.Capacity == 0 || orbQueue.Orbs.Count < orbQueue.Capacity)
            return true;
        if (!orbQueue.Orbs.All(o => o is DiscombobulatorSlottedRelic))
            return true;

        ThinkCmd.Play(new LocString("combat_messages", "NO_ORB_SLOTS"), player.Creature, SiphonTiming.NothingToChooseThinkSeconds);
        __result = Task.CompletedTask;
        return false;
    }
}

[HarmonyPatch(typeof(OrbCmd), nameof(OrbCmd.Passive))]
public static class SlottedRelicPassivePatch
{
    [HarmonyPrefix]
    public static bool Prefix(OrbModel orb, ref Task __result)
    {
        if (orb is not DiscombobulatorSlottedRelic { CurrentCooldown: > 0 })
            return true;

        __result = Task.CompletedTask;
        return false;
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
            SiphonReadyPreview.OnOrbVisualsUpdated(__instance);
        }
    }
}

[HarmonyPatch(typeof(OrbModel), nameof(OrbModel.HoverTips), MethodType.Getter)]
public static class SlottedRelicCooldownTipPatch
{
    [HarmonyPostfix]
    public static void Postfix(OrbModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        if (__instance is not DiscombobulatorSlottedRelic slottedRelic)
            return;

        var tips = __result.ToList();
        if (tips.Count > 0)
            tips[^1] = new HoverTip(slottedRelic, slottedRelic.DynamicDescription);
        tips.Add(slottedRelic.CooldownHoverTip);
        __result = tips;
    }
}