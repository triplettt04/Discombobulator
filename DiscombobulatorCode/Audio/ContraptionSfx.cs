using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Audio;

/// <summary> How big an attack sounds. An attack plays at least its card's tier, and more if it hits hard enough. </summary>
public enum SfxTier
{
    Normal,
    Heavy,
    Biggest
}

/// <summary>
/// The Discombobulator's combat sounds. Paths are res:// files, which BaseLib's PlayOneShot patch plays through ModAudio,
/// so they work anywhere the game takes an sfx string (e.g. <see cref="SfxCmd.Play(string, float)"/>).
/// </summary>
public static class ContraptionSfx
{
    private const string Folder = $"{MainFile.ResPath}/audio";

    public const string Shot = $"{Folder}/contraption_shot.mp3";
    public const string ShotLarge = $"{Folder}/contraption_shot_large.mp3";
    public const string Explosion = $"{Folder}/explosion.mp3";
    public const string LeverPull = $"{Folder}/lever_pull.mp3";
    public const string Siphon = $"{Folder}/siphon.mp3";
    public const string Cast = $"{Folder}/cast.mp3";
    public const string NoShot = $"{Folder}/no_shot.mp3";

    /// <summary> Final damage per hit (after Strength, Vulnerable, etc.) at which an attack sounds at least Heavy. </summary>
    public const decimal HeavyDamage = 15m;

    /// <summary> Final damage per hit at which an attack sounds Biggest. </summary>
    public const decimal  BiggestDamage = 30m;

    /// <summary> Lever pull for the contraption's Transfer and Reroll. </summary>
    public static void PlayLever() => SfxCmd.Play(LeverPull);

    /// <summary> Siphoning a slotted relic. </summary>
    public static void PlaySiphon() => SfxCmd.Play(Siphon, 0.7f);

    public static string PathFor(SfxTier tier) => tier switch
    {
        SfxTier.Heavy => ShotLarge,
        SfxTier.Biggest => Explosion,
        _ => Shot
    };

    public static SfxTier TierForDamage(decimal damage) =>
        damage >= BiggestDamage ? SfxTier.Biggest :
        damage >= HeavyDamage ? SfxTier.Heavy :
        SfxTier.Normal;

    #region Attack tiers

    private static readonly ConditionalWeakTable<AttackCommand, StrongBox<SfxTier>> Floors = new();

    /// <summary> Sets the minimum tier this attack sounds at. Untagged attacks are <see cref="SfxTier.Normal"/>. </summary>
    public static AttackCommand WithSfxTier(this AttackCommand command, SfxTier tier)
    {
        Floors.AddOrUpdate(command, new StrongBox<SfxTier>(tier));
        return command;
    }

    private sealed class ActiveAttack(AttackCommand command, SfxTier floor)
    {
        public AttackCommand Command { get; } = command;
        public SfxTier Floor { get; } = floor;
    }

    /// <summary> Attacks currently executing, innermost last (an attack can trigger another mid-way). </summary>
    private static readonly List<ActiveAttack> Active = [];

    internal static void Begin(AttackCommand command) =>
        Active.Add(new ActiveAttack(command, Floors.TryGetValue(command, out var floor) ? floor.Value : SfxTier.Normal));

    internal static void End(AttackCommand command)
    {
        int index = Active.FindLastIndex(a => a.Command == command);
        if (index >= 0)
            Active.RemoveAt(index);
    }

    /// <summary>
    /// Sound for the Discombobulator's "Attack" animation, which the game plays once per hit.
    /// A hit that deals 0 damage (before Block) plays <see cref="NoShot"/>, whatever the card's tier. Otherwise the tier is
    /// the attack's floor raised by its final damage per hit, so every hit of a Biggest attack explodes.
    /// </summary>
    public static string CurrentAttackSfx()
    {
        if (CurrentDiscombobulatorAttack() is not { } attack)
            return Shot;

        decimal? damage = FinalDamagePerHit(attack.Command);
        if (damage == 0m)
            return NoShot;

        var tier = (SfxTier)Math.Max((int)attack.Floor, (int)TierForDamage(damage ?? 0m));
        return PathFor(tier);
    }

    /// <summary>
    /// Whether the Discombobulator's current hit deals 0 damage (before Block): the same hits that play
    /// <see cref="NoShot"/>. The barrel doesn't flash on these.
    /// </summary>
    public static bool CurrentAttackIsNoShot() =>
        CurrentDiscombobulatorAttack() is { } attack && FinalDamagePerHit(attack.Command) == 0m;

    private static ActiveAttack? CurrentDiscombobulatorAttack() =>
        Active.Count > 0 && Active[^1].Command.Attacker?.Player?.Character is Character.Discombobulator
            ? Active[^1]
            : null;

    private static readonly AccessTools.FieldRef<AttackCommand, decimal> DamagePerHit =
        AccessTools.FieldRefAccess<AttackCommand, decimal>("_damagePerHit");

    private static readonly AccessTools.FieldRef<AttackCommand, CalculatedDamageVar?> CalculatedDamage =
        AccessTools.FieldRefAccess<AttackCommand, CalculatedDamageVar?>("_calculatedDamageVar");

    private static readonly Func<AttackCommand, IReadOnlyList<Creature>> PossibleTargets =
        AccessTools.MethodDelegate<Func<AttackCommand, IReadOnlyList<Creature>>>(
            AccessTools.Method(typeof(AttackCommand), "GetPossibleTargets"));

    private static bool _warnedDamageFailure;

    /// <summary>
    /// The damage one hit would deal to its hardest-hit target, using the same calculation the game runs when the hit lands
    /// (before Block). Read-only: it's the calculation card previews use. Null if it can't be worked out.
    /// </summary>
    private static decimal? FinalDamagePerHit(AttackCommand command)
    {
        try
        {
            var targets = PossibleTargets(command).Where(c => c.IsAlive).ToList();
            if (targets.Count == 0)
                return null;

            var dealer = command.Attacker;
            var runState = IRunState.GetFrom(targets.Append(dealer).OfType<Creature>());
            var card = command.ModelSource as CardModel;
            var calculated = CalculatedDamage(command);

            decimal best = 0m;
            foreach (var target in targets)
            {
                decimal amount = calculated?.Calculate(target) ?? DamagePerHit(command);
                decimal final = Hook.ModifyDamage(runState, target.CombatState, target, dealer, amount,
                    command.DamageProps, card, command.CardPlay, ModifyDamageHookType.All, CardPreviewMode.None, out _);
                best = Math.Max(best, final);
            }
            return best;
        }
        catch (Exception e)
        {
            if (!_warnedDamageFailure)
            {
                _warnedDamageFailure = true;
                MainFile.Logger.Warn($"Couldn't work out attack damage for its sound; using the card's tier. {e}");
            }
            return null;
        }
    }

    #endregion
}
