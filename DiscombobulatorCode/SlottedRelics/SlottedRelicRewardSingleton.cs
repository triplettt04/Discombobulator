using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public class SlottedRelicRewardSpire
{
    public static readonly SavedSpireField<Player, int> PendingCardRewards = new(() => 0, "DISCOMBOBULATOR-PENDING_CARD_REWARDS");
}

public class SlottedRelicRewardSingleton() : CustomSingletonModel(HookType.Run)
{
    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        int count = SlottedRelicRewardSpire.PendingCardRewards[player];
        if (count <= 0 || room is not CombatRoom)
            return false;

        SlottedRelicRewardSpire.PendingCardRewards[player] = 0;
        for (int i = 0; i < count; i++)
            rewards.Add(new CardReward(CardCreationOptions.ForRoom(player, room.RoomType), 3, player));
        return true;
    }

    public override Task BeforeRoomEntered(AbstractRoom room)
    {
        if (RunManager.Instance.State is not { } runState)
            return Task.CompletedTask;

        foreach (var player in runState.Players)
            SlottedRelicRewardSpire.PendingCardRewards[player] = 0;
        return Task.CompletedTask;
    }
}
