using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Cards;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class Addiction() : DiscombobulatorCard(0,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [];
    
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (IsUpgraded)
        {
            foreach (CardModel card in PileType.Hand.GetPile(Owner).Cards.Where(RerollCmd.PlayableNonReroll))
            {
                RerollCmd.AddReroll(card, cardType:CardType.Skill, cardRarity:CardRarity.Rare);
            }
        }
        else
        {
            CardModel? card = (await CardSelectCmd.FromHand(choiceContext, play.Player, new CardSelectorPrefs(
                    CardSelectorPrefsExtension.RerollSelectionPrompt,
                    1),
                RerollCmd.PlayableNonReroll,
                this))
                .FirstOrDefault();
            
            if (card == null)
                return;
            
            RerollCmd.AddReroll(card, cardType:CardType.Skill, cardRarity:CardRarity.Rare);
        }
    }
}