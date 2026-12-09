using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class Swinging() : DiscombobulatorCard(1,
    CardType.Power, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<SwingPower>(),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer)
    ];
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(1), new PowerVar<SwingPower>(4)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await CreatureCmd.TriggerAnim(
            Owner.Creature, 
            "PowerUp", 
            Owner.Character.PowerUpAnimDelay);
        
        await PowerCmd.Apply<StrengthPower>(
            choiceContext, 
            Owner.Creature, 
            DynamicVars.Strength.BaseValue, 
            Owner.Creature, 
            this);

        await PowerCmd.Apply<SwingPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[SwingPower.Key].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Strength.UpgradeValueBy(1);
        DynamicVars[SwingPower.Key].UpgradeValueBy(2);
    }
}