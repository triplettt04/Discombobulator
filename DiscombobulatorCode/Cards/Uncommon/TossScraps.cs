using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class TossScraps() : DiscombobulatorCard(0,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    public const string CalculatedString = "CalculatedCards";
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedVar(CalculatedString).WithMultiplier((card, _) => GetCardsToExhaust(card).Count)
    ];
    
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        foreach (var card in GetCardsToExhaust(this))
        {
            await CardCmd.Exhaust(choiceContext, card);
            await CardPileCmd.Draw(choiceContext, 1, Owner);
        }
    }

    private static List<CardModel> GetCardsToExhaust(CardModel source) => TransferCmd.GetZeroAttackOrBlockCards(source.Owner)
        .Where(card => card != source)
        .ToList();

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}