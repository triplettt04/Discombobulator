using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class MushroomPoolSpire
{
    public static readonly SavedSpireField<Player, List<ModelId>> Removed = new(() => [], "DISCOMBOBULATOR-MUSHROOM_REMOVED");
    public static readonly SavedSpireField<Player, List<ModelId>> Boosted = new(() => [], "DISCOMBOBULATOR-MUSHROOM_BOOSTED");
}

/// <summary>
/// Each player's pool of Mushroom debuffs. A Mushroom rolls from the pool of whoever applied it, so changes only
/// affect Mushrooms that player applies (to enemies, themselves or allies).
/// </summary>
public static class MushroomPool
{
    private static ModelId Id(MushroomPower.MushroomPowers power) => ModelDb.GetId(power.PowerType);

    public static bool IsRemoved(Player? player, MushroomPower.MushroomPowers power) =>
        player != null && (MushroomPoolSpire.Removed[player]?.Contains(Id(power)) ?? false);

    /// <summary> 0 if removed, otherwise 1 plus 1 per boost (so one boost is twice as often). </summary>
    public static int Weight(Player? player, MushroomPower.MushroomPowers power)
    {
        if (player == null)
            return 1;
        if (IsRemoved(player, power))
            return 0;
        var id = Id(power);
        return 1 + (MushroomPoolSpire.Boosted[player]?.Count(b => b == id) ?? 0);
    }

    public static List<MushroomPower.MushroomPowers> Available(Player? player) =>
        MushroomPower.SupportedPowers.Where(p => !IsRemoved(player, p)).ToList();

    public static List<MushroomPower.MushroomPowers> Pruned(Player? player) =>
        MushroomPower.SupportedPowers.Where(p => IsRemoved(player, p)).ToList();

    public static List<MushroomPower.MushroomPowers> Cultivated(Player? player) =>
        player == null ? [] : MushroomPower.SupportedPowers.Where(p => Weight(player, p) > 1).ToList();

    public static void Remove(Player player, MushroomPower.MushroomPowers power)
    {
        var removed = MushroomPoolSpire.Removed[player] ?? [];
        if (!removed.Contains(Id(power)))
            removed.Add(Id(power));
        MushroomPoolSpire.Removed[player] = removed;
    }

    public static void Boost(Player player, MushroomPower.MushroomPowers power)
    {
        var boosted = MushroomPoolSpire.Boosted[player] ?? [];
        boosted.Add(Id(power));
        MushroomPoolSpire.Boosted[player] = boosted;
    }

    public static MushroomPower.MushroomPowers Roll(Player? player, Func<int, int> nextInt)
    {
        var weighted = MushroomPower.SupportedPowers.Select(p => (Power: p, Weight: Weight(player, p))).ToList();
        int total = weighted.Sum(w => w.Weight);
        if (total <= 0)
            return MushroomPower.SupportedPowers.ElementAt(nextInt(MushroomPower.SupportedPowers.Count()));

        int roll = nextInt(total);
        foreach (var (power, weight) in weighted)
        {
            if (roll < weight)
                return power;
            roll -= weight;
        }
        return weighted.Last(w => w.Weight > 0).Power;
    }

    public static decimal EnemyAmount(MushroomPower.MushroomPowers power, int playerCount) =>
        power.ScalesWithMultiplayer ? power.EnemyAmount * playerCount : power.EnemyAmount;

    public static string Title(MushroomPower.MushroomPowers power) =>
        ModelDb.GetById<PowerModel>(Id(power)).Title.GetFormattedText();

    public static PowerModel Model(MushroomPower.MushroomPowers power) => ModelDb.GetById<PowerModel>(Id(power));
}
