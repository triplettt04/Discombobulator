using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class FreshOilPower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    private int _count = 0;
    
    public static string Name => "FreshOilPower";
    
    public override int DisplayAmount => Amount - _count;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner.Player || _count >= Amount || !TransferCmd.HasZeroAttackOrBlock(cardPlay.Card))
            return;

        await PlayerCmd.GainEnergy(1, cardPlay.Player);
        await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player);
        _count++;
        InvokeDisplayAmountChanged();
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        _count = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }
}