using Discombobulator.DiscombobulatorCode.Cards;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class HandfulOfHerbs() : DiscombobulatorCard(2,
    CardType.Power, CardRarity.Rare,
    TargetType.AllAllies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HandfulOfHerbsPower>(2)];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<HerbPower>()];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await PowerCmd.Apply<HandfulOfHerbsPower>(
            choiceContext, 
            Owner.Creature, 
            DynamicVars[HandfulOfHerbsPower.Name].BaseValue, 
            Owner.Creature, 
            this);

        await PowerCmd.Remove<MushroomPower>(Owner.Creature);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[HandfulOfHerbsPower.Name].UpgradeValueBy(1);
    }
}