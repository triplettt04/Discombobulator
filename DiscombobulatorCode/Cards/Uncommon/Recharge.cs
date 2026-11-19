using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.History;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class Recharge() : DiscombobulatorCard(0,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CooldownVar(0)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var siphonCount = ModCombatHistory.Siphons(play.Player).Count(e =>
            e.HappenedThisTurn(CombatState));

        await SiphonCmd.Cooldown(
            siphonCount, 
            CooldownType.Current, 
            true, 
            choiceContext, 
            play.Player, 
            this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}