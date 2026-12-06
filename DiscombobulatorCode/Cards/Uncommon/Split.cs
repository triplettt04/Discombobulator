using Discombobulator.DiscombobulatorCode.Cards.Token;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class Split() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new BlockVar(12, ValueProp.Move),
        new TransferVar(6)
    ];
    
    public override bool GainsBlock => true;
    
    public override bool GainsScrap => true;
    
    public override IEnumerable<CardKeyword> CanonicalKeywords => [DiscombobulatorKeywords.Transfer];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Scrap>()];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if(CombatState == null)
            return;
        
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

        var scrap = (await Scrap.CreateInHand(play.Player, 1, CombatState, play.Player)).FirstOrDefault();

        if(scrap == null)
            return;
        
        await TransferCmd.Transfer(
            this,
            DynamicVars[TransferVar.Key].BaseValue,
            TransferKind.Block,
            choiceContext,
            Owner,
            this,
            targetCard: scrap);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars[TransferVar.Key].UpgradeValueBy(1);
    }
}