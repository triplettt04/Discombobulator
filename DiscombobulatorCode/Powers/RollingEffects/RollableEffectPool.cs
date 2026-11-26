using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers.RollingEffects;

/// <summary>
/// Each player's pool of effects for one <see cref="RollingEffectPower{TSelf}"/>. The power rolls from the pool of
/// whoever applied it, so changes only affect that player's applications (to enemies, themselves or allies).
/// Effects can be removed or boosted; both are saved per player.
/// <para>
/// Create one per power as a <c>static readonly</c> field, and run that class's static constructor at mod load
/// (see MainFile) so the saved fields exist before a save is loaded.
/// </para>
/// </summary>
public sealed class RollableEffectPool
{
    private readonly SavedSpireField<Player, List<ModelId>> _removed;
    private readonly SavedSpireField<Player, List<ModelId>> _boosted;

    /// <summary> Every effect the power can roll, in a fixed order. </summary>
    public IReadOnlyList<RollableEffect> Effects { get; }

    public RollableEffectPool(string saveKeyPrefix, IReadOnlyList<RollableEffect> effects)
    {
        Effects = effects;
        _removed = new SavedSpireField<Player, List<ModelId>>(() => [], saveKeyPrefix + "_REMOVED");
        _boosted = new SavedSpireField<Player, List<ModelId>>(() => [], saveKeyPrefix + "_BOOSTED");
    }

    public bool IsRemoved(Player? player, RollableEffect effect) =>
        player != null && (_removed[player]?.Contains(effect.Id) ?? false);

    /// <summary> 0 if removed, otherwise 1 plus 1 per boost (so one boost is twice as often). </summary>
    public int Weight(Player? player, RollableEffect effect)
    {
        if (player == null)
            return 1;
        if (IsRemoved(player, effect))
            return 0;
        var id = effect.Id;
        return 1 + (_boosted[player]?.Count(b => b == id) ?? 0);
    }

    public List<RollableEffect> Available(Player? player) => Effects.Where(e => !IsRemoved(player, e)).ToList();

    public List<RollableEffect> RemovedEffects(Player? player) => Effects.Where(e => IsRemoved(player, e)).ToList();

    public List<RollableEffect> BoostedEffects(Player? player) =>
        player == null ? [] : Effects.Where(e => Weight(player, e) > 1).ToList();

    public void Remove(Player player, RollableEffect effect)
    {
        var removed = _removed[player] ?? [];
        if (!removed.Contains(effect.Id))
            removed.Add(effect.Id);
        _removed[player] = removed;
    }

    public void Boost(Player player, RollableEffect effect)
    {
        var boosted = _boosted[player] ?? [];
        boosted.Add(effect.Id);
        _boosted[player] = boosted;
    }

    /// <summary>
    /// Rolls an effect by weight from those that can go on a player or an enemy (<paramref name="forEnemy"/>).
    /// If every one of those is removed, rolls evenly from all of them. Returns <c>null</c> if none can.
    /// </summary>
    public RollableEffect? Roll(Player? player, bool forEnemy, Func<int, int> nextInt)
    {
        var eligible = Effects.Where(e => e.CanTarget(forEnemy)).ToList();
        if (eligible.Count == 0)
            return null;

        var weighted = eligible.Select(e => (Effect: e, Weight: Weight(player, e))).ToList();
        int total = weighted.Sum(w => w.Weight);
        if (total <= 0)
            return eligible[nextInt(eligible.Count)];

        int roll = nextInt(total);
        foreach (var (effect, weight) in weighted)
        {
            if (roll < weight)
                return effect;
            roll -= weight;
        }
        return weighted.Last(w => w.Weight > 0).Effect;
    }
}