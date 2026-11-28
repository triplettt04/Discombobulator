using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Cards.Ancient;

public class Amalgamate() : DiscombobulatorCard(0,
    CardType.Skill, CardRarity.Ancient,
    TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [DiscombobulatorKeywords.Transfer];
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CardsVar(1),
        new TransferVar(0)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (Owner.PlayerCombatState == null)
            return;
        
        CardModel? attackCard = PileType.Draw.GetPile(play.Player).Cards
            .Where(c => c.Type == CardType.Attack)
            .ToList()
            .UnstableShuffle(play.Player.RunState.Rng.CombatCardSelection)
            .Take(1)
            .FirstOrDefault();

        if (attackCard == null)
        {
            //Try one more time after shuffling discard pile into draw pile
            await CardPileCmd.Shuffle(choiceContext, Owner);
            attackCard = PileType.Draw.GetPile(play.Player).Cards
                .Where(c => c.Type == CardType.Attack)
                .ToList()
                .UnstableShuffle(play.Player.RunState.Rng.CombatCardSelection)
                .Take(1)
                .FirstOrDefault();
        }
            
        
        if(attackCard != null)
            await CardPileCmd.Add(attackCard, PileType.Hand);

        var targets = Owner.PlayerCombatState.AllCards
            .Where(c => c.Type == CardType.Attack && (IsUpgraded || c.Pile?.Type == PileType.Hand));
        
        await TransferCmd.TransferToTargets(
            this,
            targets,
            DynamicVars[TransferVar.Key].BaseValue,
            TransferKind.Damage,
            choiceContext,
            play.Player,
            this);
    }
}