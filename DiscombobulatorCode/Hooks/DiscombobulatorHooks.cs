using Discombobulator.DiscombobulatorCode.History;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;
using Discombobulator.DiscombobulatorCode.Commands;

namespace Discombobulator.DiscombobulatorCode.Hooks;

public interface IAfterSiphoned
{
    Task AfterSiphoned(PlayerChoiceContext choiceContext, SiphonedEntry siphon);
}

public interface IAfterTransferred
{
    Task AfterTransferred(PlayerChoiceContext choiceContext, TransferredEntry transfer);
}

public interface IAfterRerolled
{
    Task AfterRerolled(PlayerChoiceContext choiceContext, RerolledEntry reroll);
}

public interface IModifySiphonCooldown
{
    int ModifySiphonCooldown(SiphonedEntry siphon, int cooldown);

    Task AfterModifyingSiphonCooldown(PlayerChoiceContext choiceContext, SiphonedEntry siphon) => Task.CompletedTask;
}

public interface IModifySiphonTriggerCount
{
    int ModifySiphonTriggerCount(DiscombobulatorSlottedRelic slottedRelic, int triggerCount);

    Task AfterModifyingSiphonTriggerCount(PlayerChoiceContext choiceContext, DiscombobulatorSlottedRelic slottedRelic) => Task.CompletedTask;
}

public interface IModifyTransferBonus
{
    decimal ModifyTransferBonus(Player player, TransferKind kind, decimal bonus);
}

public interface IModifyRerollOptions
{
    int ModifyRerollOptions(Player player, CardModel card, int options);
}

public interface IModifySlottedRelicVar
{
    decimal ModifySlottedRelicVar(DiscombobulatorSlottedRelic slottedRelic, DynamicVar dynamicVar, decimal amount);
}

public static class DiscombobulatorHooks
{
    public static decimal ModifySlottedRelicVar(
        ICombatState combatState,
        DiscombobulatorSlottedRelic relic,
        DynamicVar dynamicVar,
        decimal amount)
    {
        foreach (AbstractModel model in Hook.IterateCombatHookListeners(combatState))
        {
            if (model is IModifySlottedRelicVar listener)
                amount = listener.ModifySlottedRelicVar(relic, dynamicVar, amount);
        }

        return Math.Max(amount, 0);
    }

    public static decimal ModifyTransferBonus(Player player, TransferKind kind, decimal bonus) =>
        ModifyTransferBonus(player, kind, bonus, out _);

    /// <param name="modifiers">Each listener that changed the bonus, and by how much.</param>
    public static decimal ModifyTransferBonus(Player player, TransferKind kind, decimal bonus,
        out List<(AbstractModel Model, decimal Change)> modifiers)
    {
        modifiers = [];
        if (player.Creature.CombatState is not { } combatState)
            return bonus;

        foreach (AbstractModel model in Hook.IterateCombatHookListeners(combatState))
        {
            if (model is not IModifyTransferBonus listener)
                continue;
            decimal modified = listener.ModifyTransferBonus(player, kind, bonus);
            if (modified != bonus)
                modifiers.Add((model, modified - bonus));
            bonus = modified;
        }

        return bonus;
    }

    public static int ModifyRerollOptions(Player player, CardModel card, int options) =>
        ModifyRerollOptions(player, card, options, out _);

    /// <param name="modifiers">Each listener that changed the option count, and by how much.</param>
    public static int ModifyRerollOptions(Player player, CardModel card, int options,
        out List<(AbstractModel Model, int Change)> modifiers)
    {
        modifiers = [];
        if (player.Creature.CombatState is not { } combatState)
            return options;

        foreach (AbstractModel model in Hook.IterateCombatHookListeners(combatState))
        {
            if (model is not IModifyRerollOptions listener)
                continue;
            int modified = listener.ModifyRerollOptions(player, card, options);
            if (modified != options)
                modifiers.Add((model, modified - options));
            options = modified;
        }

        return Math.Max(options, 1);
    }

    /// <summary> A listener that changed a Siphon's trigger count or cooldown, and by how much (its own step only). </summary>
    public readonly record struct SiphonModifier(AbstractModel Model, int Change);

    public static int ModifySiphonTriggerCount(
        DiscombobulatorSlottedRelic slottedRelic,
        int triggerCount,
        out List<SiphonModifier> modifiers)
    {
        modifiers = [];
        if (slottedRelic.Owner.Creature.CombatState is not { } combatState)
            return triggerCount;

        foreach (AbstractModel model in Hook.IterateCombatHookListeners(combatState))
        {
            if (model is not IModifySiphonTriggerCount listener)
                continue;

            int modified = Math.Max(listener.ModifySiphonTriggerCount(slottedRelic, triggerCount), 0);
            if (modified != triggerCount)
                modifiers.Add(new SiphonModifier(model, modified - triggerCount));
            triggerCount = modified;
        }

        return triggerCount;
    }

    public static Task AfterModifyingSiphonTriggerCount(
        PlayerChoiceContext choiceContext,
        DiscombobulatorSlottedRelic slottedRelic,
        IReadOnlyCollection<SiphonModifier> modifiers) =>
        modifiers.Count == 0
            ? Task.CompletedTask
            : Dispatch<IModifySiphonTriggerCount>(choiceContext, slottedRelic.Owner.Creature.CombatState,
                l => l.AfterModifyingSiphonTriggerCount(choiceContext, slottedRelic),
                m => modifiers.Any(x => x.Model == m));

    public static int ModifySiphonCooldown(SiphonedEntry siphon, int cooldown, out List<SiphonModifier> modifiers)
    {
        modifiers = [];
        if (siphon.Player.Creature.CombatState is not { } combatState)
            return cooldown;

        foreach (AbstractModel model in Hook.IterateCombatHookListeners(combatState))
        {
            if (model is not IModifySiphonCooldown listener)
                continue;

            int modified = Math.Max(listener.ModifySiphonCooldown(siphon, cooldown), 0);
            if (modified != cooldown)
                modifiers.Add(new SiphonModifier(model, modified - cooldown));
            cooldown = modified;
        }

        return cooldown;
    }

    public static Task AfterModifyingSiphonCooldown(
        PlayerChoiceContext choiceContext,
        SiphonedEntry siphon,
        IReadOnlyCollection<SiphonModifier> modifiers) =>
        modifiers.Count == 0
            ? Task.CompletedTask
            : Dispatch<IModifySiphonCooldown>(choiceContext, siphon.Player.Creature.CombatState,
                l => l.AfterModifyingSiphonCooldown(choiceContext, siphon),
                m => modifiers.Any(x => x.Model == m));

    public static Task AfterSiphoned(PlayerChoiceContext choiceContext, SiphonedEntry siphon) =>
        Dispatch<IAfterSiphoned>(choiceContext, siphon.Player.Creature.CombatState,
            l => l.AfterSiphoned(choiceContext, siphon));

    public static Task AfterTransferred(PlayerChoiceContext choiceContext, TransferredEntry transfer) =>
        Dispatch<IAfterTransferred>(choiceContext, transfer.Player.Creature.CombatState,
            l => l.AfterTransferred(choiceContext, transfer));

    public static Task AfterRerolled(PlayerChoiceContext choiceContext, RerolledEntry reroll) =>
        Dispatch<IAfterRerolled>(choiceContext, reroll.Player.Creature.CombatState,
            l => l.AfterRerolled(choiceContext, reroll));

    private static async Task Dispatch<TListener>(
        PlayerChoiceContext choiceContext,
        ICombatState? combatState,
        Func<TListener, Task> invoke,
        Func<AbstractModel, bool>? include = null)
        where TListener : class
    {
        if (combatState == null)
            return;

        foreach (AbstractModel model in Hook.IterateCombatHookListeners(combatState))
        {
            if (model is not TListener listener || (include != null && !include(model)))
                continue;

            choiceContext.PushModel(model);
            try
            {
                await invoke(listener);
                model.InvokeExecutionFinished();
            }
            finally
            {
                choiceContext.PopModel(model);
            }
        }
    }
}