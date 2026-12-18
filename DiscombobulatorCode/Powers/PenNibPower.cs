using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class PenNibPower() : RelicIconPower<PenNib>
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    private bool _modified = false;
    public static string Name => "PenNibPower";

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if(_modified)
            await PowerCmd.Decrement(this);
        _modified = false;
    }
    
    public override Decimal ModifyDamageMultiplicative(
        Creature? target,
        Decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if(!props.IsPoweredAttack() || cardSource == null || dealer != Owner && dealer != Owner.Player?.Osty)
            return 1;

        _modified = true;
        return 2;
    }
}