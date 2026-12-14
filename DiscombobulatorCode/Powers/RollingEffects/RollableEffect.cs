using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers.RollingEffects;

/// <summary>
/// One power a <see cref="RollingEffectPower{TSelf}"/> can roll (e.g. Mushroom's Poison), with how much it applies.
/// </summary>
/// <param name="PowerType"> The power to apply. Must be a <see cref="PowerModel"/> type. </param>
/// <param name="PlayerAmount"> Amount applied to a player. </param>
/// <param name="EnemyAmount"> Amount applied to an enemy, or <c>null</c> if the effect is players only. </param>
/// <param name="ScalesWithMultiplayer"> Whether the enemy amount is multiplied by the number of players. The player amount never scales. Ignored for powers the base game already scales (see <see cref="AmountFor"/>). </param>
public readonly record struct RollableEffect(
    Type PowerType,
    decimal PlayerAmount,
    decimal? EnemyAmount,
    bool ScalesWithMultiplayer)
{
    public ModelId Id => ModelDb.GetId(PowerType);
    public PowerModel Model => ModelDb.GetById<PowerModel>(Id);
    public string Title => Model.Title.GetFormattedText();

    /// <summary> False for players-only effects (no <see cref="EnemyAmount"/>). </summary>
    public bool AllowsEnemies => EnemyAmount != null;

    /// <summary> Whether this effect can be rolled for, or spread to, a player or an enemy. </summary>
    public bool CanTarget(bool isEnemy) => !isEnemy || AllowsEnemies;

    /// <summary>
    /// The amount for a player or an enemy. 0 for an enemy if the effect is players only.
    /// Powers the base game already scales for enemies in multiplayer (e.g. Regen, Plating) aren't scaled here too:
    /// PowerCmd.Apply scales them by the player count and the act's multiplier, so scaling here as well doubled them.
    /// </summary>
    public decimal AmountFor(bool isEnemy, int playerCount)
    {
        decimal amount = isEnemy ? EnemyAmount ?? 0 : PlayerAmount;
        return isEnemy && ScalesWithMultiplayer && !Model.ShouldScaleInMultiplayer ? amount * playerCount : amount;
    }
}