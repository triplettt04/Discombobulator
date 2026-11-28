using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Common;

public class Recharge() : DiscombobulatorCard(0,
    CardType.Skill, CardRarity.Common,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CooldownVar(0)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DiscombobulatorKeywords.Siphon, DiscombobulatorKeywords.Cooldown];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted)];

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