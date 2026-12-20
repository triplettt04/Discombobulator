using Discombobulator.DiscombobulatorCode.Relics.Upgrades;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Basic;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics;

public interface IUpgradableRelic
{
    int MaxUpgradeLevel => 1;

    /// <summary> Applies one upgrade level (<paramref name="newLevel"/> is the level being reached). Change DynamicVars here. </summary>
    void OnUpgrade(int newLevel);
}

/// <summary>
/// Upgrades of relics in the inventory. The level is saved on the relic instance
/// (<see cref="SlottedRelicsSpire.RelicLevel"/>) and moves to <see cref="SlottedRelicUpgrades"/> while the relic is slotted.
/// <para>
/// The relic-form effect comes from, in order: <see cref="IUpgradableRelic"/> (mod relics), a hand-picked
/// <see cref="CustomRelicUpgrade"/> (see <see cref="RelicUpgradeRegistry"/>), or the relic's slotted variant's
/// <see cref="DiscombobulatorSlottedRelic.UpgradeRelic"/> (mirroring the slotted upgrade onto same-named vars).
/// Vanilla relics read their numbers from DynamicVars when their hooks run, so changing BaseValue changes behaviour.
/// </para>
/// </summary>
public static class RelicUpgrades
{
    /// <summary> Upgrade badges on relics already on screen refresh on this. </summary>
    public static event Action<RelicModel>? LevelChanged;

    public static int GetLevel(RelicModel relic) => SlottedRelicsSpire.RelicLevel[relic];

    public static void SetLevel(RelicModel relic, int level)
    {
        SlottedRelicsSpire.RelicLevel[relic] = Math.Max(level, 0);
        Sync(relic);
        LevelChanged?.Invoke(relic);
    }

    /// <summary>
    /// A copy of an owned relic one level higher, for display only. It keeps the relic's state, which descriptions show.
    /// </summary>
    public static RelicModel UpgradedCopyForDisplay(RelicModel relic)
    {
        var copy = (RelicModel)relic.MutableClone();
        SlottedRelicsSpire.AppliedRelicLevel[copy] = SlottedRelicsSpire.AppliedRelicLevel[relic];
        SetLevel(copy, GetLevel(relic) + 1);
        return copy;
    }

    public static int MaxLevel(RelicModel relic) =>
        relic is IUpgradableRelic upgradable ? upgradable.MaxUpgradeLevel
        : RelicUpgradeRegistry.For(relic.Id) is { } upgrade ? upgrade.MaxLevel
        : SlottedDefinition(relic.Id)?.MaxUpgradeLevel ?? 0;

    public static bool CanUpgrade(RelicModel relic) => GetLevel(relic) < MaxLevel(relic);

    /// <summary>
    /// Upgrades a relic once and queues its one-time effect. Pass <paramref name="recordAnalytics"/> false for a
    /// relic that isn't owned yet (Black Star+, Shovel+): its effect then runs once it's obtained.
    /// <paramref name="source"/> is what gave the upgrade, for analytics (<see cref="Analytics.ModAnalytics.RelicUpgraded"/>).
    /// </summary>
    public static bool Upgrade(RelicModel relic, bool recordAnalytics = true, string? source = null)
    {
        if (!CanUpgrade(relic))
            return false;
        SetLevel(relic, GetLevel(relic) + 1);
        if (recordAnalytics)
            Analytics.ModAnalytics.RelicUpgraded(relic, source);
        if (RelicUpgradeRegistry.For(relic.Id) != null)
            SlottedRelicsSpire.PendingUpgradeEffects[relic]++;
        return true;
    }

    /// <summary>
    /// Queues the one-time effects of upgrades bought while the relic is slotted. They wait until it's unslotted
    /// (<see cref="MoveSlottedEffects"/>).
    /// </summary>
    public static void QueueSlottedEffect(Player player, ModelId relicId, int count = 1)
    {
        if (count <= 0 || RelicUpgradeRegistry.For(relicId) == null)
            return;
        var pending = SlottedRelicsSpire.PendingSlottedUpgradeEffects[player] ?? [];
        pending.AddRange(Enumerable.Repeat(relicId, count));
        SlottedRelicsSpire.PendingSlottedUpgradeEffects[player] = pending;
    }

    /// <summary> Removes a slotted relic's queued effects, returning how many there were. </summary>
    public static int ClearSlottedEffects(Player player, ModelId relicId)
    {
        var pending = SlottedRelicsSpire.PendingSlottedUpgradeEffects[player] ?? [];
        int count = pending.RemoveAll(id => id == relicId);
        SlottedRelicsSpire.PendingSlottedUpgradeEffects[player] = pending;
        return count;
    }

    /// <summary>
    /// Moves the effects queued while slotted onto the <paramref name="unslotted"/> relic. They run at the next
    /// <see cref="RunUpgradeEffects(Player)"/>.
    /// </summary>
    public static void MoveSlottedEffects(Player player, RelicModel unslotted) =>
        SlottedRelicsSpire.PendingUpgradeEffects[unslotted] += ClearSlottedEffects(player, unslotted.Id);

    /// <summary>
    /// Runs the <see cref="Upgrades.CustomRelicUpgrade.OnUpgraded"/> effects that <see cref="Upgrade(RelicModel)"/> queued.
    /// The Merchant service runs them right away; upgrades made while combat is ending (Tinkerer's Pouch) run just
    /// before that combat's rewards, or on entering the next non-combat room (see RelicUpgradeEffectPatches).
    /// The queue is saved, and each effect is dequeued before it runs so a reload never repeats it.
    /// </summary>
    public static async Task RunUpgradeEffects(RelicModel relic)
    {
        var upgrade = RelicUpgradeRegistry.For(relic.Id);
        while (SlottedRelicsSpire.PendingUpgradeEffects[relic] is var pending and > 0)
        {
            SlottedRelicsSpire.PendingUpgradeEffects[relic] = pending - 1;
            if (upgrade == null)
                continue;
            // An effect with no text right now would do nothing, so the description gets no line for it.
            bool hasEffect = upgrade.UpgradeEffectText(relic) != null;
            // Each queued effect gets the level its own upgrade reached.
            await upgrade.OnUpgraded(relic, GetLevel(relic) - pending + 1);
            if (hasEffect)
                SlottedRelicsSpire.AppliedUpgradeEffects[relic]++;
        }
    }

    /// <summary>
    /// The line an upgraded relic keeps under its description for the upgrade effects that have run, in normal
    /// colours: "Upon upgrade, …", with the count if it ran more than once. Null if none have run.
    /// </summary>
    public static LocString? AppliedEffectLine(RelicModel relic)
    {
        int count = SlottedRelicsSpire.AppliedUpgradeEffects[relic];
        if (count <= 0 || RelicUpgradeRegistry.For(relic.Id)?.AppliedEffectText(relic) is not { } effect)
            return null;
        var line = new LocString("static_hover_tips", "DISCOMBOBULATOR-UPGRADE_EFFECT.lineApplied");
        line.Add("Count", count);
        line.Add("Effect", effect.GetFormattedText());
        return line;
    }

    /// <summary> Runs the queued effects of every relic in the inventory. Slotted relics' effects keep waiting. </summary>
    public static async Task RunUpgradeEffects(Player player)
    {
        foreach (var relic in player.Relics.ToList())
            await RunUpgradeEffects(relic);
    }

    public static bool Upgrade(Player player, ModelId relicId, string? source = null)
    {
        if (SlottedRelicCatalog.SlottedIds(player).Contains(relicId))
            return SlottedRelicUpgrades.Upgrade(player, relicId, source);

        return player.Relics.FirstOrDefault(r => r.Id == relicId) is { } relic && Upgrade(relic, source: source);
    }

    public static void TransferLevel(RelicModel from, RelicModel to)
    {
        int level = GetLevel(from);
        if (level > 0)
            SetLevel(to, Math.Max(level, GetLevel(to)));
    }

    /// <summary>
    /// Applies the upgrades this instance hasn't received yet. Only ever adds, so calling it again is harmless;
    /// it never resets vars, since some relics write runtime state into their vars.
    /// </summary>
    public static void Sync(RelicModel relic)
    {
        int target = Math.Min(GetLevel(relic), MaxLevel(relic));
        int applied = SlottedRelicsSpire.AppliedRelicLevel[relic];
        if (applied >= target)
            return;

        while (applied < target)
            ApplyOne(relic, ++applied);

        SlottedRelicsSpire.AppliedRelicLevel[relic] = applied;
        relic.DynamicVars.FinalizeUpgrade();
    }

    /// <summary> Whether the title shows as upgraded ("Anchor+"). </summary>
    public static bool ShowsUpgraded(RelicModel relic) =>
        relic.IsMutable && GetLevel(relic) > 0 && HasRelicUpgrade(relic.Id);

    private static readonly Dictionary<ModelId, bool> HasRelicUpgradeCache = new();

    /// <summary>
    /// Whether upgrading this relic changes anything in its relic form. True if any var has changed.
    /// </summary>
    public static bool HasRelicUpgrade(ModelId relicId)
    {
        if (HasRelicUpgradeCache.TryGetValue(relicId, out bool cached))
            return cached;

        var canonical = ModelDb.GetById<RelicModel>(relicId);
        bool result;
        if (canonical is IUpgradableRelic)
        {
            result = true;
        }
        else if (RelicUpgradeRegistry.For(relicId) is { } upgrade)
        {
            result = upgrade.MaxLevel > 0;
        }
        else if (SlottedDefinition(relicId) == null)
        {
            result = false;
        }
        else
        {
            try
            {
                var probe = canonical.ToMutable();
                var before = probe.DynamicVars.Values.ToDictionary(v => v.Name, v => v.BaseValue);
                ApplyOne(probe, 1);
                result = probe.DynamicVars.Values.Any(v => !before.TryGetValue(v.Name, out var old) || old != v.BaseValue);
            }
            catch (Exception e)
            {
                MainFile.Logger.Warn($"Couldn't probe relic upgrade for {relicId}: {e.Message}");
                result = true;
            }
        }

        HasRelicUpgradeCache[relicId] = result;
        return result;
    }

    private static void ApplyOne(RelicModel relic, int newLevel)
    {
        if (relic is IUpgradableRelic upgradable)
            upgradable.OnUpgrade(newLevel);
        else if (RelicUpgradeRegistry.For(relic.Id) is { } upgrade)
            upgrade.Apply(relic, newLevel);
        else
            SlottedDefinition(relic.Id)?.UpgradeRelic(relic, newLevel);
    }

    private static DiscombobulatorSlottedRelic? SlottedDefinition(ModelId relicId) =>
        SlottedRelicCatalog.ForRelic(relicId) is var slotted and not MorePebbles ? slotted : null;
}