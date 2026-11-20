using System.Reflection;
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

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        int debuffs = DebuffsPerTrigger(Amount);

        for (int i = 0; i < debuffs && Owner.IsAlive; i++)
            await ApplyRandomDebuff();

        if (Owner.IsAlive)
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, -debuffs, null, null);
        else
            await Cmd.CustomScaledWait(0.1f, 0.25f);
    }

    private async Task ApplyRandomDebuff()
    {
        int nextRng = CombatState.RunState.Rng.Niche.NextInt(SupportedPowers.Count());
        
        var power = SupportedPowers
            .ElementAt(nextRng);
        
        if (!typeof(PowerModel).IsAssignableFrom(power.PowerType) || power.PowerType.IsAbstract)
            throw new ArgumentException("Not a mapped PowerModel type.", nameof(power.PowerType));
        
        MethodInfo closedApply = ApplyDefinition.Value.MakeGenericMethod(power.PowerType);
        decimal multiplier = CombatState.Players.Count;
        decimal scale = Owner.IsEnemy ? power.EnemyAmount : power.PlayerAmount;
        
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
    }
}