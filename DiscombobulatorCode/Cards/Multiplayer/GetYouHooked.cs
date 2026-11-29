using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Cards.Multiplayer;

public class GetYouHooked() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Rare,
    TargetType.AnyAlly)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (play.Target?.Player == null)
            return;

        CardModel? card = (await CardSelectCmd.FromHand(
            choiceContext,
            play.Target.Player,
            new CardSelectorPrefs(CardSelectorPrefsExtension.RerollSelectionPrompt, 1),
            c => c.Type == CardType.Attack && !c.Keywords.Contains(CardKeyword.Eternal),
            this)).FirstOrDefault();

        if (card == null)
            return;
        
        RerollCmd.AddReroll(card, cardType:CardType.Attack, cardRarity:CardRarity.Rare);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}