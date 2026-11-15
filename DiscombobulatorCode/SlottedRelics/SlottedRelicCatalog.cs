using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

/// <summary> Maps relics to their slotted versions. </summary>
public static class SlottedRelicCatalog
{
    private static Dictionary<ModelId, DiscombobulatorSlottedRelic>? _byRelicId;
    private static Dictionary<ModelId, DiscombobulatorSlottedRelic>? _bySlottedId;

    private static Dictionary<ModelId, DiscombobulatorSlottedRelic> BySlottedId =>
        _bySlottedId ??= ModelDb.All
            .OfType<DiscombobulatorSlottedRelic>()
            .ToDictionary(s => s.Id);

    private static Dictionary<ModelId, DiscombobulatorSlottedRelic> ByRelicId =>
        _byRelicId ??= BySlottedId.Values
            .Where(s => s is not MorePebbles)
            .GroupBy(s => s.RelicId)
            .ToDictionary(g => g.Key, g => g.First());

    private static DiscombobulatorSlottedRelic Default =>
        BySlottedId[ModelDb.GetId<MorePebbles>()];

    /// <summary> The canonical slotted version of a relic: its own, or <see cref="MorePebbles"/>. </summary>
    public static DiscombobulatorSlottedRelic ForRelic(ModelId relicId) =>
        ByRelicId.GetValueOrDefault(relicId) ?? Default;

    public static DiscombobulatorSlottedRelic ForRelic(RelicModel relic) => ForRelic(relic.Id);

    /// <summary> A mutable slotted relic for <paramref name="relicId"/>, linked to that relic (icon, disabling). </summary>
    public static DiscombobulatorSlottedRelic Create(ModelId relicId)
    {
        var slotted = (DiscombobulatorSlottedRelic)ForRelic(relicId).ToMutable();
        slotted.RelicId = relicId;
        return slotted;
    }

    /// <summary> Name of the relic a slotted relic belongs to (More Pebbles' own title isn't specific). </summary>
    public static LocString RelicTitle(DiscombobulatorSlottedRelic slotted) =>
        ModelDb.GetById<RelicModel>(slotted.RelicId).Title;

    /// <summary> Number of slots available for slotted relics (one per orb slot). </summary>
    public static int SlotCount(Player player) => player.Character.BaseOrbSlotCount;

    /// <summary> The player's slotted relic ids, creating the saved list if it doesn't exist yet. </summary>
    public static List<ModelId> SlottedIds(Player player)
    {
        var ids = SlottedRelicsSpire.SlottedRelics[player];
        if (ids == null)
        {
            ids = [];
            SlottedRelicsSpire.SlottedRelics[player] = ids;
        }

        for (int i = 0; i < ids.Count; i++)
        {
            if (BySlottedId.TryGetValue(ids[i], out var legacy))
                ids[i] = legacy.RelicId;
        }
        return ids;
    }

    public static bool IsSlotted(Player player, RelicModel relic) => SlottedIds(player).Contains(relic.Id);
}