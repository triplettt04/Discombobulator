using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Every <see cref="CustomRelicUpgrade"/> in this assembly, by relic id. </summary>
public static class RelicUpgradeRegistry
{
    private static Dictionary<ModelId, CustomRelicUpgrade>? _byRelicId;

    private static Dictionary<ModelId, CustomRelicUpgrade> ByRelicId
    {
        get
        {
            if (_byRelicId != null)
                return _byRelicId;
            _byRelicId = Build();
            // After assigning: reading a relic's vars looks up its upgrade here.
            Validate(_byRelicId.Values);
            return _byRelicId;
        }
    }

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
        MainFile.Logger.Info($"Registered {result.Count} relic upgrades.");
        return result;
    }

    private static void Validate(IEnumerable<CustomRelicUpgrade> upgrades)
    {
        foreach (var upgrade in upgrades)
        {
            try
            {
                var vars = ModelDb.GetById<RelicModel>(upgrade.RelicId).DynamicVars;
                var missing = upgrade.RequiredVars.Where(key => !vars.ContainsKey(key)).ToList();
                if (missing.Count > 0)
                    MainFile.Logger.Warn($"{upgrade.GetType().Name}: {upgrade.RelicId} has no var {string.Join(", ", missing)}; that part of its upgrade is skipped.");
            }
            catch (Exception e)
            {
                MainFile.Logger.Warn($"Couldn't check relic upgrade {upgrade.GetType().Name}: {e.Message}");
            }
        }
    }
}