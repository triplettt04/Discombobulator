using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Discombobulator.DiscombobulatorCode.Audio;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class Fling() : DiscombobulatorCard(2,
    CardType.Attack, CardRarity.Uncommon,
    TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(8, ValueProp.Move), 
        new PowerVar<MushroomPower>(1),
        new PowerVar<HerbPower>(1)
    ];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<MushroomPower>(),
        HoverTipFactory.FromPower<HerbPower>()
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (CombatState == null)
            return;
        
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .WithSfxTier(SfxTier.Heavy)
            .Execute(choiceContext);
        
        await MushroomPower.GiveToAll(
            choiceContext, 
            CombatState?.HittableEnemies, 
            DynamicVars[MushroomPower.Name].BaseValue, 
            Owner.Creature, 
            this, this);
        
        await HerbPower.Give(
            choiceContext, 
            Owner.Creature, 
            DynamicVars[HerbPower.Name].BaseValue, 
            Owner.Creature, 
            this, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1);
        DynamicVars[MushroomPower.Name].UpgradeValueBy(1);
    }
}