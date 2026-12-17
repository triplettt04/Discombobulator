using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Retains the Hand on the first 2 turns of combat instead of 1. </summary>
public class RingingTriangleUpgrade : CustomRelicUpgrade<RingingTriangle>
{
    public const string TurnsKey = "Turns";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(TurnsKey, 1)];

    protected override void Apply(RingingTriangle relic, int newLevel) => relic.DynamicVars[TurnsKey].UpgradeValueBy(1);

    /// <summary> Retain Hand counts down one stack per turn, so extra stacks are extra turns. </summary>
    [HarmonyPatch(typeof(RingingTriangle), nameof(RingingTriangle.AfterRoomEntered))]
    internal static class Patch
    {
        private static void Postfix(RingingTriangle __instance, AbstractRoom room, ref Task __result)
        {
            int extra = IntValue(__instance, TurnsKey, 1) - 1;
            if (extra <= 0 || room is not CombatRoom)
                return;

            var creature = __instance.Owner.Creature;
            __result = UpgradePatching.Then(__result, () =>
                PowerCmd.Apply<RetainHandPower>(new ThrowingPlayerChoiceContext(), creature, extra, creature, null));
        }
    }
}
