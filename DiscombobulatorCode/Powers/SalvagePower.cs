using Discombobulator.DiscombobulatorCode.Cards.Token;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class SalvagePower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    public static string Name => "SalvagePower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Scrap>()];
    
    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext, 
        CombatSide side, 
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.Player == null || Owner.CombatState == null)
            return;
        
        Flash();
        Creature? target;

        for (var i = 0; i < Amount; i++)
        {
            var scrap = (await Scrap.CreateInHand(
                Owner.Player, 
                1, 
                Owner.CombatState, 
                Owner.Player))
                .First();
            
            scrap.AddKeyword(CardKeyword.Exhaust);
            
            target = Owner.Player?.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);

            if (target == null)
                return;

            await CardCmd.AutoPlay(choiceContext, scrap, target);
        }
    }
}