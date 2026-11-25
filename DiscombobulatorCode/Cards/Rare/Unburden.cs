using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class Unburden() : DiscombobulatorCard(-1,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [];
    
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    
    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        int count = ResolveEnergyXValue();
        if (IsUpgraded)
            ++count;
        
        var cards = await CardSelectCmd.FromCombatPile(
            choiceContext, 
            PileType.Discard.GetPile(Owner), 
            Owner,
            new CardSelectorPrefs(CardSelectorPrefsExtension.ExhaustDiscardPrompt, 0, count));

        foreach (var card in cards)
            await CardCmd.Exhaust(choiceContext, card);

        await PlayerCmd.GainEnergy(cards.Count() * 2, Owner);
    }
}