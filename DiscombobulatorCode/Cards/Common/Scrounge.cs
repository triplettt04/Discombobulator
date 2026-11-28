using Discombobulator.DiscombobulatorCode.Cards.Token;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Common;

public class Scrounge() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Common,
    TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<HerbPower>()];
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HerbPower>(2)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await PowerCmd.Apply<HerbPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[HerbPower.Name].BaseValue,
            Owner.Creature,
            null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[HerbPower.Name].UpgradeValueBy(1);
    }
}