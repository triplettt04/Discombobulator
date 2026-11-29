using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class VeggiesFirst() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Rare,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<MushroomPower>(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<MushroomPower>()];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var target = play.Target ?? throw new ArgumentNullException(nameof(play.Target));

        await PowerCmd.Apply<MushroomPower>(
            choiceContext, 
            target, 
            DynamicVars[MushroomPower.Name].BaseValue, 
            Owner.Creature, 
            this);
        
        var mushroom = target.GetPower<MushroomPower>();
        if (mushroom == null)
            return;

        await mushroom.Trigger(choiceContext, CombatState?.HittableEnemies, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[MushroomPower.Name].UpgradeValueBy(1);
    }
}