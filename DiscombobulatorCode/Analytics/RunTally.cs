using BaseLib.Patches.Saves;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Per-player run counters for analytics, saved with the run so they survive save and continue.
/// There are two bags: run totals, and the same counters split by the floor they happened on (one fight per floor).
/// Storage only: gameplay code records through <see cref="ModAnalytics"/>, which owns the key formats.
/// Keys starting with "_" are bookkeeping and are left out of the uploaded row.
/// </summary>
public static class RunTally
{
    private static readonly SavedSpireField<Player, Dictionary<string, int>> Field =
        CreateField("DISCOMBOBULATOR-ANALYTICS_TALLY");

    // Keys are "<floor>|<counter key>", so the bag stays a flat string-to-int map like the run totals
    private static readonly SavedSpireField<Player, Dictionary<string, int>> FloorField =
        CreateField("DISCOMBOBULATOR-ANALYTICS_FLOOR_TALLY");

    private const char FloorSeparator = '|';

    private static SavedSpireField<Player, Dictionary<string, int>> CreateField(string name) =>
        new(() => new Dictionary<string, int>(), name)
        {
            Serializer = static (bag, writer) =>
            {
                writer.WriteInt(bag.Count);
                foreach (var (key, count) in bag)
                {
                    writer.WriteString(key);
                    writer.WriteInt(count);
                }
            },
            Deserializer = static reader =>
            {
                var bag = new Dictionary<string, int>();
                int count = reader.ReadInt();
                for (int i = 0; i < count; i++)
                {
                    var key = reader.ReadString();
                    bag[key] = reader.ReadInt();
                }
                return bag;
            }
        };

    /// <summary> Registers the save type. Call from the mod initializer, before the fields are first used. </summary>
    public static void Register()
    {
        ExtendedSaveTypes.RegisterDictionarySaveType<string, int>();
        _ = Field;
        _ = FloorField;
    }

    private static Dictionary<string, int>? Bag(SavedSpireField<Player, Dictionary<string, int>> field, Player? player)
    {
        if (player == null)
            return null;
        var bag = field[player];
        if (bag == null)
        {
            bag = new Dictionary<string, int>();
            field[player] = bag;
        }
        return bag;
    }

    /// <summary> Adds to a run counter. Never throws: analytics must not break gameplay. </summary>
    public static void Add(Player? player, string key, int amount = 1)
    {
        if (amount <= 0)
            return;
        try
        {
            if (Bag(Field, player) is { } bag)
                bag[key] = bag.GetValueOrDefault(key) + amount;
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Analytics tally '{key}' failed: {e.Message}");
        }
    }

    public static void Add(Player? player, string prefix, AbstractModel? model, int amount = 1) =>
        Add(player, prefix + Label(model), amount);

    /// <summary> Adds to a run counter and to the same counter for the player's current floor. </summary>
    public static void AddOnFloor(Player? player, string key, int amount = 1)
    {
        Add(player, key, amount);
        if (amount <= 0)
            return;
        try
        {
            if (player?.RunState is not { } runState || Bag(FloorField, player) is not { } bag)
                return;
            var floorKey = $"{runState.TotalFloor}{FloorSeparator}{key}";
            bag[floorKey] = bag.GetValueOrDefault(floorKey) + amount;
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Analytics floor tally '{key}' failed: {e.Message}");
        }
    }

    public static void AddOnFloor(Player? player, string prefix, AbstractModel? model, int amount = 1) =>
        AddOnFloor(player, prefix + Label(model), amount);

    public static void Set(Player? player, string key, int value)
    {
        try
        {
            if (Bag(Field, player) is { } bag)
                bag[key] = value;
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Analytics tally '{key}' failed: {e.Message}");
        }
    }

    public static int Get(Player? player, string key)
    {
        try
        {
            return Bag(Field, player)?.GetValueOrDefault(key) ?? 0;
        }
        catch (Exception e)
        {
            MainFile.Logger.Warn($"Analytics tally '{key}' failed: {e.Message}");
            return 0;
        }
    }

    /// <summary> The player's run counters, without bookkeeping keys. </summary>
    public static IEnumerable<KeyValuePair<string, int>> Export(Player player) =>
        (Bag(Field, player) ?? []).Where(kv => !kv.Key.StartsWith('_')).OrderBy(kv => kv.Key, StringComparer.Ordinal);

    /// <summary> The player's counters by floor number (1-based, as <c>TotalFloor</c> counts), without bookkeeping keys. </summary>
    public static Dictionary<int, List<KeyValuePair<string, int>>> ExportByFloor(Player player)
    {
        var floors = new Dictionary<int, List<KeyValuePair<string, int>>>();
        foreach (var (floorKey, count) in (Bag(FloorField, player) ?? []).OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            int split = floorKey.IndexOf(FloorSeparator);
            if (split <= 0 || !int.TryParse(floorKey.AsSpan(0, split), out int floor))
                continue;
            var key = floorKey[(split + 1)..];
            if (key.StartsWith('_'))
                continue;
            if (!floors.TryGetValue(floor, out var list))
                floors[floor] = list = [];
            list.Add(new(key, count));
        }
        return floors;
    }

    public static string Label(AbstractModel? model) => Label(model?.Id);

    /// <summary> The model's id exactly as the game writes it (e.g. DISCOMBOBULATOR-STRIKE), so tally keys join with deck and relic ids. </summary>
    public static string Label(ModelId? id) => id?.Entry ?? "unknown";
}
