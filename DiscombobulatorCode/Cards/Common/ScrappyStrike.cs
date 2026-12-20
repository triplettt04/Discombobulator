using Discombobulator.DiscombobulatorCode.Cards.Token;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Discombobulator.DiscombobulatorCode.Audio;

namespace Discombobulator.DiscombobulatorCode.Cards.Common;

public class ScrappyStrike() : DiscombobulatorCard(1,
    CardType.Attack, CardRarity.Common,
    TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15, ValueProp.Move)];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Scrap>()];
    
    public override bool GainsScrap => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (play.Target == null || CombatState == null)
            return;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .WithSfxTier(SfxTier.Heavy)
            .Execute(choiceContext);
        
        List<Scrap> scraps = Scrap.Create(Owner, 3, CombatState).ToList();
        CardPileAddResult drawResult = await CardPileCmd.AddGeneratedCardToCombat(scraps[0], PileType.Draw, Owner, CardPilePosition.Random);
        CardPileAddResult discardResult = await CardPileCmd.AddGeneratedCardToCombat(scraps[1], PileType.Discard, Owner);
        
        await CardPileCmd.AddGeneratedCardToCombat(scraps[2], PileType.Hand, Owner);
        
        CardCmd.PreviewCardPileAdd(new List<CardPileAddResult>
        {
            drawResult,
            discardResult
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
    }
}