using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class ReusePower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Name => "ReusePower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];
    
    public override Decimal ModifyDamageAdditive(
        Creature? target,
        Decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? card,
        CardPlay? cardPlay)
    {
        return Owner != dealer || !props.IsPoweredAttack() || card == null || TransferCmd.CardDamage(card) != 0 ? 0M : Amount;
    }

    public override decimal ModifyBlockAdditive(
        Creature target, 
        decimal block, 
        ValueProp props, 
        CardModel? cardSource, 
        CardPlay? cardPlay)
    {
        return cardSource == null || !cardSource.GainsBlock || TransferCmd.CardBlock(cardSource) != 0 ? 0 : Amount;
    }
}