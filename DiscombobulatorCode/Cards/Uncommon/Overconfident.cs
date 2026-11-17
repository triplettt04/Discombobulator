using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class Overconfident() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new SiphonVar(0)];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll),
        HoverTipFactory.FromCard<Clumsy>()
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await SiphonCmd.SiphonAll(choiceContext, Owner, this);

        CardModel? chosenCard;

        if (IsUpgraded)
        {
            chosenCard = (await CardSelectCmd.FromHand(
                choiceContext,
                Owner,
                new CardSelectorPrefs(CardSelectorPrefsExtension.RerollClumsyPrompt, 1),
                c => c is not Clumsy,
                this)).FirstOrDefault();
        }
        else
        {
            chosenCard = Owner.RunState.Rng.CombatCardSelection.NextItem(
                PileType.Hand.GetPile(Owner).Cards
                    .Where(c => c is not Clumsy));
        }
        
        if (chosenCard == null)
            return;
        
        if (chosenCard.DeckVersion != null)
            RerollQueueSingleton.RemoveFromDeck.Add(chosenCard.DeckVersion);
        
        //Remove the old card
        RerollQueueSingleton.AddToDeck.Remove(chosenCard);

        CardPileAddResult? transformedCardResult = await CardCmd.Transform(
            chosenCard, 
            CombatState.CreateCard<Clumsy>(Owner));

        //Add to removal/addition queue
        if(transformedCardResult is { success: true })
            RerollQueueSingleton.AddToDeck.Add(transformedCardResult.Value.cardAdded);
        
    }

    protected override void OnUpgrade()
    {
        CurrentUpgradeLevel = 1;
    }
}