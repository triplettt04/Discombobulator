using System.Reflection;
using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class MushroomPower() : DiscombobulatorPower
{
    public static string Name => "MushroomPower";
    
    public override PowerType Type =>
        PowerType.Debuff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    public struct MushroomPowers(Type powerType, decimal playerAmount, decimal enemyAmount, bool scalesWithMultiplayer)
    {
        public readonly Type PowerType = powerType;
        public readonly decimal PlayerAmount = playerAmount;
        public readonly decimal EnemyAmount = enemyAmount;
        public readonly bool ScalesWithMultiplayer = scalesWithMultiplayer;
    }
    
    public static IEnumerable<MushroomPowers> SupportedPowers =>
    [
        new (typeof(StrengthPower), -1, -1, false),
        new (typeof(DexterityPower), -1, -3, true),
        new (typeof(DemisePower), 1, 2, true),
        new (typeof(DoomPower), 3, 10, true),
        new (typeof(PoisonPower), 2, 4, true),
        new (typeof(ShrinkPower), 1, 1, false),
        new (typeof(VulnerablePower), 1, 1, false),
        new (typeof(WeakPower), 1, 1, false),
        new (typeof(ManglePower), 2, 3, false),
        new (typeof(DebilitatePower), 1, 1, false),
        new (typeof(FrailPower), 1, 2, false),
        new (typeof(TaintedPower), 2, 3, true),
        new (typeof(StranglePower), 1, 2, true), 
    ];

    public static readonly EffectBatch GiveBatch = new();

    public static async Task GiveToAll(PlayerChoiceContext choiceContext, IEnumerable<Creature>? targets, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        using (GiveBatch.Begin())
            await PowerCmd.Apply<MushroomPower>(choiceContext, targets, amount, applier, cardSource);
    }

    public static int AmountAfterTrigger(int amount) => amount <= 1 ? 0 : (amount + 1) / 2;

    public static int DebuffsPerTrigger(int amount) => amount - AmountAfterTrigger(amount);

    private static readonly Lazy<MethodInfo> ApplyDefinition = new(() =>
    {
        var signature = new[]
        {
            typeof(PlayerChoiceContext),
            typeof(Creature),
            typeof(Decimal),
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

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        await Trigger();
    }

    public async Task<IReadOnlyList<MushroomPowers>> Trigger(
        IEnumerable<Creature>? spreadTo = null,
        CardModel? cardSource = null)
    {
        int debuffs = DebuffsPerTrigger(Amount);
        var rolled = new List<MushroomPowers>();
        var others = spreadTo?.Where(creature => creature != Owner).ToList() ?? [];

        for (int i = 0; i < debuffs && Owner.IsAlive; i++)
        {
            var power = RollDebuff();
            rolled.Add(power);

            await ApplyDebuff(power, Owner, cardSource);

            foreach (var other in others.Where(creature => creature.IsAlive))
                await ApplyDebuff(power, other, cardSource);
        }

        if (Owner.IsAlive)
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, -debuffs, null, null);
        else
            await Cmd.CustomScaledWait(0.1f, 0.25f);

        return rolled;
    }

    private MushroomPowers RollDebuff() =>
        MushroomPool.Roll(Applier?.Player, max => CombatState.RunState.Rng.Niche.NextInt(max));

    private async Task ApplyDebuff(MushroomPowers power, Creature target, CardModel? cardSource)
    {
        if (!typeof(PowerModel).IsAssignableFrom(power.PowerType) || power.PowerType.IsAbstract)
            throw new ArgumentException("Not a mapped PowerModel type.", nameof(power.PowerType));
        
        MethodInfo closedApply = ApplyDefinition.Value.MakeGenericMethod(power.PowerType);
        decimal multiplier = CombatState.Players.Count;
        decimal scale = target.IsEnemy ? power.EnemyAmount : power.PlayerAmount;
        
        var task = (Task)closedApply.Invoke(
            null,
            [
                new ThrowingPlayerChoiceContext(),
                target,
                power.ScalesWithMultiplayer ? scale * multiplier : scale,
                Applier,
                cardSource,
                false
            ])!;

        await task;
    }
}