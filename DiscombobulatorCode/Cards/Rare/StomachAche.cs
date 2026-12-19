using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class StomachAche() : DiscombobulatorCard(0,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MushroomPower>(4)];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<MushroomPower>()];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await MushroomPower.Give(
            choiceContext, 
            Owner.Creature, 
            1, 
            Owner.Creature, 
            this, this);
        
        await MushroomPower.GiveToAll(
            choiceContext, 
            CombatState?.HittableEnemies, 
            DynamicVars[MushroomPower.Name].BaseValue, 
            Owner.Creature, 
            this, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[MushroomPower.Name].UpgradeValueBy(2);
    }
}