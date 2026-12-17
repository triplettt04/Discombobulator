using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Playing a Power makes 2 random cards in the Hand free instead of 1. </summary>
public class MummifiedHandUpgrade : CustomRelicUpgrade<MummifiedHand>
{
    public const string CardsKey = "Cards";

    public override IEnumerable<DynamicVar> ExtraVars => [new CardsVar(1)];

    protected override void Apply(MummifiedHand relic, int newLevel) => relic.DynamicVars[CardsKey].UpgradeValueBy(1);

    /// <summary>
    /// Runs the (synchronous) hook again for each extra card. A card made free no longer costs anything, so the base
    /// game's selection prefers a different one.
    /// </summary>
    [HarmonyPatch(typeof(MummifiedHand), nameof(MummifiedHand.AfterCardPlayed))]
    internal static class Patch
    {
        [ThreadStatic] private static bool _repeating;

        private static void Postfix(MummifiedHand __instance, PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            int extra = IntValue(__instance, CardsKey, 1) - 1;
            if (_repeating || extra <= 0)
                return;

            _repeating = true;
            try
            {
                for (int i = 0; i < extra; i++)
                    _ = __instance.AfterCardPlayed(choiceContext, cardPlay);
            }
            finally
            {
                _repeating = false;
            }
        }
    }
}
