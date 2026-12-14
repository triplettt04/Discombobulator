using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Every <see cref="CustomRelicUpgrade"/> in this assembly, by relic id. </summary>
public static class RelicUpgradeRegistry
{
    private static Dictionary<ModelId, CustomRelicUpgrade>? _byRelicId;

    private static Dictionary<ModelId, CustomRelicUpgrade> ByRelicId => _byRelicId ??= Build();

    public static CustomRelicUpgrade? For(ModelId relicId) => ByRelicId.GetValueOrDefault(relicId);

    public static IEnumerable<CustomRelicUpgrade> All => ByRelicId.Values;

    private static Dictionary<ModelId, CustomRelicUpgrade> Build()
    {
        var result = new Dictionary<ModelId, CustomRelicUpgrade>();
        var types = typeof(CustomRelicUpgrade).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsClass: true } && typeof(CustomRelicUpgrade).IsAssignableFrom(t));

        foreach (var type in types)
        {
            try
            {
                var upgrade = (CustomRelicUpgrade)Activator.CreateInstance(type)!;
                if (!result.TryAdd(upgrade.RelicId, upgrade))
                    MainFile.Logger.Warn($"Duplicate relic upgrade for {upgrade.RelicId}: {type.Name} ignored, keeping {result[upgrade.RelicId].GetType().Name}.");
            }
            catch (Exception e)
            {
                MainFile.Logger.Warn($"Couldn't register relic upgrade {type.Name}: {e.Message}");
            }
        }
        return result;
    }
}