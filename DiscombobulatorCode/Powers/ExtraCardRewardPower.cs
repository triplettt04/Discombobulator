using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class ExtraCardRewardPower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Name => "ExtraCardRewardPower";

    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (Owner.Player is { } player)
            SlottedRelicRewardSpire.PendingCardRewards[player] += Amount;
        return Task.CompletedTask;
    }
}
