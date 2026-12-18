using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class ChemicalXPower() : RelicIconPower<ChemicalX>
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Name => "ChemicalXPower";

    public override int ModifyXValue(CardModel card, int originalValue)
    {
        if (card.Owner != Owner.Player)
            return originalValue;

        return originalValue + Amount;
    }
}