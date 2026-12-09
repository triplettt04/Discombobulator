using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class TheBootPower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Key => "TheBootPower";

    public const string _threshold = "Threshold";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(_threshold, 5)];

    public override Decimal ModifyHpLostAfterOstyLate(
        Creature target,
        Decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        return dealer != Owner && dealer != Owner.Player?.Osty || target == Owner || !props.IsPoweredAttack() 
               || amount % DynamicVars[_threshold].IntValue == 0 ? 
            amount : amount + DynamicVars[_threshold].IntValue - amount % DynamicVars[_threshold].IntValue;
    }

    public override Task AfterModifyingHpLostAfterOsty()
    {
        Flash();
        return Task.CompletedTask;
    }
}