using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Draws 1 more card than it discarded. </summary>
public class GamblingChipUpgrade : CustomRelicUpgrade<GamblingChip>
{
    public const string CardsKey = "Cards";

    public override IEnumerable<DynamicVar> ExtraVars => [new CardsVar(0)];

    protected override void Apply(GamblingChip relic, int newLevel) => relic.DynamicVars[CardsKey].UpgradeValueBy(1);

    private static readonly Lazy<Func<RelicModel, LocString>?> SelectionScreenPrompt = UpgradePatching.Bind(
        "RelicModel.SelectionScreenPrompt", () => AccessTools.MethodDelegate<Func<RelicModel, LocString>>(
            AccessTools.PropertyGetter(typeof(RelicModel), "SelectionScreenPrompt")));

    /// <summary> Replaces the hook once upgraded: the base game's version can't draw more than it discarded. </summary>
    [HarmonyPatch(typeof(GamblingChip), nameof(GamblingChip.AfterPlayerTurnStart))]
    internal static class Patch
    {
        private static bool Prefix(GamblingChip __instance, PlayerChoiceContext choiceContext, Player player, ref Task __result)
        {
            int extra = IntValue(__instance, CardsKey, 0);
            if (extra <= 0 || SelectionScreenPrompt.Value is not { } prompt)
                return true;

            __result = Upgraded(__instance, choiceContext, player, extra, prompt(__instance));
            return false;
        }

        private static async Task Upgraded(GamblingChip relic, PlayerChoiceContext choiceContext, Player player, int extra,
            LocString prompt)
        {
            if (player != relic.Owner || relic.Owner.PlayerCombatState == null || relic.Owner.PlayerCombatState.TurnNumber > 1)
                return;

            var prefs = new CardSelectorPrefs(prompt, 0, 999999999);
            var discarded = (await CardSelectCmd.FromHandForDiscard(choiceContext, relic.Owner, prefs, null, relic)).ToList();
            if (discarded.Count != 0)
                await CardCmd.DiscardAndDraw(choiceContext, discarded, discarded.Count + extra);
            else
                await CardPileCmd.Draw(choiceContext, extra, player);
        }
    }
}
