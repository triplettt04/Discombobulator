using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Commands;

/// <summary>
/// Changes to a combat card's base damage and Block that last for the combat: Transfers, and cards or potions that
/// raise a base value directly. Not saved, since combat cards aren't either.
/// </summary>
public class CombatTransferModifier : BaseValueModifier
{
    public CombatTransferModifier()
    {
        // After PermanentTransferModifier: a Transfer could take from the permanent change, so it has to be back first
        Priority = 1;
    }

    /// <summary> Adds <paramref name="delta"/> to the card's base value. The caller keeps the value from going below 0. </summary>
    public static void ChangeBaseValue(CardModel card, TransferKind kind, decimal delta)
    {
        if (delta == 0)
            return;

        var modifier = card.GetModifier<CombatTransferModifier>();
        if (modifier == null)
        {
            CardModifier.AddModifier<CombatTransferModifier>(card);
            modifier = card.GetModifier<CombatTransferModifier>()!;
        }

        modifier.Change(card, kind, delta);
    }
}
