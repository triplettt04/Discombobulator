using System.Reflection;
using Discombobulator.DiscombobulatorCode.Analytics;
using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers.RollingEffects;

/// <summary>
/// A stacking power that, when it triggers, rolls random effects from its applier's <see cref="RollableEffectPool"/>
/// and applies them to its owner (and optionally spreads them), then loses the stacks it used.
/// Each trigger uses half the stacks, rounded up (1 stack uses 1).
/// <para>
/// A subclass sets <see cref="DiscombobulatorPower.Type"/>, declares its effects and a static
/// <see cref="RollableEffectPool"/> named <c>Pool</c>, returns it from <see cref="EffectPool"/>, and can
/// override <see cref="AfterAutoPrePlayPhaseEnteredEarly"/> (when it triggers), <see cref="RollEffect"/> or
/// <see cref="ApplyEffect"/>.
/// </para>
/// </summary>
/// <typeparam name="TSelf"> The concrete power, so static helpers like <see cref="GiveToAll"/> apply the right power. </typeparam>
public abstract class RollingEffectPower<TSelf> : DiscombobulatorPower where TSelf : RollingEffectPower<TSelf>
{
    public override PowerStackType StackType => PowerStackType.Counter;

    protected abstract RollableEffectPool EffectPool { get; }

    /// <summary> Fixed prefix for this power's analytics keys (e.g. "mushroom"). Never a class name, so renames don't split the data. </summary>
    public abstract string AnalyticsKey { get; }

    /// <summary>
    /// Groups applications made together (see <see cref="GiveToAll"/>), so per-application effects
    /// can tell one batch from the next. One batch per power type.
    /// </summary>
    public static readonly EffectBatch GiveBatch = new();

    /// <summary> Applies this power to every target as one batch. </summary>
    /// <param name="source">The card, relic, power, potion or enchantment applying it, for analytics.</param>
    public static async Task GiveToAll(PlayerChoiceContext choiceContext, IEnumerable<Creature>? targets, decimal amount,
        Creature? applier, CardModel? cardSource, AbstractModel? source)
    {
        using (GiveBatch.Begin())
        using (ModAnalytics.ApplyingFrom(source))
            await PowerCmd.Apply<TSelf>(choiceContext, targets, amount, applier, cardSource);
    }

    /// <summary>
    /// <see cref="PowerCmd.Apply{T}(PlayerChoiceContext, Creature, decimal, Creature, CardModel, bool)"/>, recording
    /// <paramref name="source"/> (the card, relic, power, potion or enchantment applying it) for analytics.
    /// Apply this power through here or <see cref="GiveToAll"/>, never PowerCmd directly, so every application has a source.
    /// </summary>
    public static async Task Give(PlayerChoiceContext choiceContext, Creature target, decimal amount, Creature? applier,
        CardModel? cardSource, AbstractModel? source)
    {
        using (ModAnalytics.ApplyingFrom(source))
            await PowerCmd.Apply<TSelf>(choiceContext, target, amount, applier, cardSource);
    }

    /// <inheritdoc cref="Give(PlayerChoiceContext, Creature, decimal, Creature?, CardModel?, AbstractModel?)"/>
    public static async Task Give(PlayerChoiceContext choiceContext, IEnumerable<Creature>? targets, decimal amount,
        Creature? applier, CardModel? cardSource, AbstractModel? source)
    {
        using (ModAnalytics.ApplyingFrom(source))
            await PowerCmd.Apply<TSelf>(choiceContext, targets, amount, applier, cardSource);
    }

    public static int AmountAfterTrigger(int amount) => amount <= 1 ? 0 : (amount + 1) / 2;

    public static int EffectsPerTrigger(int amount) => amount - AmountAfterTrigger(amount);
    
    public override async Task AfterAutoPrePlayPhaseEnteredEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == TriggeringPlayer)
            await Trigger(choiceContext, turnStartOf: player);
    }
    
    protected Player? TriggeringPlayer =>
        Owner.Player
        ?? (Applier?.Player is { Creature.IsAlive: true } applierPlayer ? applierPlayer : null)
        ?? CombatState.Players.FirstOrDefault(p => p.Creature.IsAlive);
    
    /// <param name="source">What made it trigger outside turn start (a card or potion), for analytics. Defaults to <paramref name="cardSource"/>.</param>
    /// <param name="turnStartOf">The player whose turn start triggered it; null for any other trigger.</param>
    public async Task<IReadOnlyList<RollableEffect>> Trigger(
        PlayerChoiceContext choiceContext,
        IEnumerable<Creature>? spreadTo = null,
        CardModel? cardSource = null,
        AbstractModel? source = null,
        Player? turnStartOf = null)
    {
        int count = EffectsPerTrigger(Amount);
        var rolled = new List<RollableEffect>();
        var others = spreadTo?.Where(creature => creature != Owner).ToList() ?? [];

        for (int i = 0; i < count && Owner.IsAlive; i++)
        {
            // Null when nothing in the pool can go on the owner (e.g. an enemy with only players-only effects).
            if (RollEffect() is not { } effect)
                break;
            rolled.Add(effect);

            await ApplyEffect(effect, Owner, cardSource);

            // Players-only effects aren't spread to enemies.
            foreach (var other in others.Where(creature => creature.IsAlive && effect.CanTarget(creature.IsEnemy)))
                await ApplyEffect(effect, other, cardSource);
        }

        if (turnStartOf != null)
            ModAnalytics.RollingTriggeredAtTurnStart(turnStartOf, AnalyticsKey, rolled.Count);
        else
            ModAnalytics.RollingTriggered(CreditedPlayer, AnalyticsKey, source ?? cardSource, rolled.Count);

        if (Owner.IsAlive)
            await PowerCmd.ModifyAmount(choiceContext, this, -count, null, null);
        else
            await Cmd.CustomScaledWait(0.1f, 0.25f);

        return rolled;
    }

    /// <summary> The player analytics credits: whoever applied it (whose pool it rolls from), else whoever it triggers for. </summary>
    private Player? CreditedPlayer => Applier?.Player ?? Applier?.PetOwner ?? TriggeringPlayer;

    /// <summary> Rolls an effect that can go on the owner, or <c>null</c> if there isn't one. </summary>
    protected virtual RollableEffect? RollEffect() =>
        EffectPool.Roll(Applier?.Player, Owner.IsEnemy, max => CombatState.RunState.Rng.Niche.NextInt(max));

    protected virtual async Task ApplyEffect(RollableEffect effect, Creature target, CardModel? cardSource)
    {
        if (!typeof(PowerModel).IsAssignableFrom(effect.PowerType) || effect.PowerType.IsAbstract)
            throw new ArgumentException("Not a mapped PowerModel type.", nameof(effect));

        MethodInfo closedApply = ApplyDefinition.Value.MakeGenericMethod(effect.PowerType);
        decimal amount = effect.AmountFor(target.IsEnemy, CombatState.Players.Count);

        var task = (Task)closedApply.Invoke(
            null,
            [new ThrowingPlayerChoiceContext(), target, amount, Applier, cardSource, false])!;

        await task;

        if (CreditedPlayer is { } credited)
            ModAnalytics.RollingEffectApplied(credited, AnalyticsKey, effect.Id, target, amount);
    }

    private static readonly Lazy<MethodInfo> ApplyDefinition = new(() =>
    {
        var signature = new[]
        {
            typeof(PlayerChoiceContext),
            typeof(Creature),
            typeof(decimal),
            typeof(Creature),
            typeof(CardModel),
            typeof(bool)
        };

        return typeof(PowerCmd)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method =>
                method.Name == nameof(PowerCmd.Apply) &&
                method.IsGenericMethodDefinition &&
                method.GetGenericArguments().Length == 1 &&
                method.GetParameters()
                    .Select(parameter => parameter.ParameterType)
                    .SequenceEqual(signature));
    });
}