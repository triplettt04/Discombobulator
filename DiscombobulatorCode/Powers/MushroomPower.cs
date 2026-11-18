using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;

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
        new (typeof(DoomPower), 5, 10, true),
        new (typeof(PoisonPower), 2, 4, true),
        new (typeof(ShrinkPower), 1, 1, false),
        new (typeof(VulnerablePower), 1, 1, false),
        new (typeof(WeakPower), 1, 1, false),
        new (typeof(ManglePower), 2, 3, false),
        new (typeof(DebilitatePower), 1, 1, false),
        new (typeof(FrailPower), 1, 2, false),
        new (typeof(TaintedPower), 3, 3, true),
        new (typeof(StranglePower), 2, 2, true), 
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        int nextRng = CombatState.RunState.Rng.Niche.NextInt(SupportedPowers.Count());
        
        var power = SupportedPowers
            .ElementAt(nextRng);
        
        if (!typeof(PowerModel).IsAssignableFrom(power.PowerType) || power.PowerType.IsAbstract)
            throw new ArgumentException("Not a mapped PowerModel type.", nameof(power.PowerType));
        
        //Build the generic method for Apply<T>(...) for whichever power is selected
        var signature = new[]
        {
            typeof(PlayerChoiceContext),
            typeof(Creature),
            typeof(Decimal),
            typeof(Creature),
            typeof(CardModel),
            typeof(bool)
        };
        
        MethodInfo applyDefinition = typeof(PowerCmd)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method =>
                method.Name == nameof(PowerCmd.Apply) &&
                method.IsGenericMethodDefinition &&
                method.GetGenericArguments().Length == 1 &&
                method.GetParameters()
                    .Select(parameter => parameter.ParameterType)
                    .SequenceEqual(signature));
        
        MethodInfo closedApply = applyDefinition.MakeGenericMethod(power.PowerType);
        decimal multiplier = CombatState.Players.Count;
        decimal scale = player.Creature.IsEnemy ? power.EnemyAmount : power.PlayerAmount;
        
        var task = (Task)closedApply.Invoke(
            null,
            [
                new ThrowingPlayerChoiceContext(),
                Owner,
                power.ScalesWithMultiplayer ? scale * multiplier : scale,
                Applier,
                null,
                false
            ])!;

        await task;

        if (Owner.IsAlive)
            await PowerCmd.Decrement(this);
        else
            await Cmd.CustomScaledWait(0.1f, 0.25f);
    }
}