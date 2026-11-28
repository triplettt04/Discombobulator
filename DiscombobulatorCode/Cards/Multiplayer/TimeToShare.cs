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

public class TimeToShare() : DiscombobulatorCard(2,
    CardType.Skill, CardRarity.Rare,
    TargetType.AnyAlly)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (play.Target?.Player == null || CombatState == null)
            return;

        CardModel? card = (await CardSelectCmd.FromHand(
            choiceContext,
            play.Target.Player,
            new CardSelectorPrefs(CardSelectorPrefsExtension.TransferDamageFromSelectionPrompt(false, transferAll: true), 1),
            c => c.Type == CardType.Attack,
            this)).FirstOrDefault();

        if (card == null)
            return;
        
        List<CardModel> targetCards = [];

        foreach (var ally in CombatState.Allies)
        {
            if (ally.Player == null)
                continue;
            foreach (var allyCard in PileType.Hand.GetPile(ally.Player).Cards)
            {
                if(allyCard.Type == CardType.Attack && allyCard != card)
                    targetCards.Add(allyCard);
            }
                
        }
        
        await TransferCmd.TransferToTargets(card, targetCards, TransferCmd.CardDamage(card), TransferKind.Damage, choiceContext, Owner, this, transferAll: true);
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}