using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class Invent() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        IEnumerable<CardModel> allCards =
            Owner.Character.CardPool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint);
        
        List<CardModel> cards =
        [
            CardFactory.GetDistinctForCombat(Owner,
                allCards.Where(c => c.DynamicVars.ContainsKey(TransferVar.Key)),
                1,
                Owner.RunState.Rng.CombatCardGeneration).First(),
            CardFactory.GetDistinctForCombat(Owner,
                allCards.Where(c => c.DynamicVars.ContainsKey(RerollVar.Key)),
                1,
                Owner.RunState.Rng.CombatCardGeneration).First(),
            CardFactory.GetDistinctForCombat(Owner,
                allCards.Where(c => c.DynamicVars.ContainsKey(SiphonVar.Key)),
                1,
                Owner.RunState.Rng.CombatCardGeneration).First()
        ];

        var card = await CardSelectCmd.FromChooseACardScreen(choiceContext, cards, Owner, true);

        if (card == null)
            return;
        
        card.SetToFreeThisTurn();
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}