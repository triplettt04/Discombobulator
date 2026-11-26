using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class LockedAndLoadedPower() : DiscombobulatorPower
{
    public static string Name => "LockedAndLoadedPower";
    
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    private int _decrementAmount = 0;

    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        Decimal originalCost,
        out Decimal modifiedCost)
    {
        RerollModifier? modifier = card.GetModifier<RerollModifier>();
        if (card.Owner.Creature != Owner || modifier == null || originalCost == 0)
        {
            modifiedCost = originalCost;
            return false;
        }
        modifiedCost = originalCost - 1;
        _decrementAmount++;
        return true;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        while (_decrementAmount > 0)
        {
            _decrementAmount--;
            await PowerCmd.Decrement(this);
        }
    }
}