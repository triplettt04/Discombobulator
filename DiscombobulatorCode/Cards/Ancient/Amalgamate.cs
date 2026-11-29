using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Ancient;

public class Amalgamate() : DiscombobulatorCard(0,
    CardType.Skill, CardRarity.Ancient,
    TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [DiscombobulatorKeywords.Transfer];
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (Owner.PlayerCombatState == null)
            return;
        
        var selectCard = (await CardSelectCmd.FromHand(
            choiceContext,
            play.Player,
            new CardSelectorPrefs(CardSelectorPrefsExtension.TransferDamageFromSelectionPrompt(
                local: true,
                transferAll: true,
                allPiles: IsUpgraded), 1),
            c => c.Type == CardType.Attack,
            this)).FirstOrDefault();

        if (selectCard == null)
            return;
        
        var targets = Owner.PlayerCombatState.AllCards
            .Where(c => c != selectCard && c.Type == CardType.Attack && (IsUpgraded || c.Pile?.Type == PileType.Hand));
        
        await TransferCmd.TransferToTargets(
            selectCard,
            targets,
            TransferCmd.CardDamage(selectCard),
            TransferKind.Damage,
            choiceContext,
            play.Player,
            this);
    }
}