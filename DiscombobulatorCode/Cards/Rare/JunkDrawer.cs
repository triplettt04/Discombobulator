using Discombobulator.DiscombobulatorCode.Cards.Token;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Discombobulator.DiscombobulatorCode.Audio;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class JunkDrawer() : DiscombobulatorCard(1,
    CardType.Attack, CardRarity.Rare,
    TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(21, ValueProp.Move)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Scrap>()];
    
    public override bool GainsScrap => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if(CombatState == null)
            return;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_heavy_blunt")
            .WithSfxTier(SfxTier.Heavy)
            .WithHitVfxSpawnedAtBase()
            .Execute(choiceContext);
        
        int num = CardPile.MaxCardsInHand - CardPile.GetCards(Owner, PileType.Hand).Count();
        List<CardModel> cards = [];
        for (int index = 0; index < num; ++index)
            cards.Add(CombatState.CreateCard<Scrap>(Owner));
        
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
    }
}