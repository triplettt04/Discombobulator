using Discombobulator.DiscombobulatorCode.History;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;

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

public static class DiscombobulatorHooks
{
    public static int ModifySiphonCooldown(SiphonedEntry siphon, int cooldown, out List<AbstractModel> modifiers)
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
                modifiers.Add(model);
            cooldown = modified;
        }

        return cooldown;
    }

    public static Task AfterModifyingSiphonCooldown(
        PlayerChoiceContext choiceContext,
        SiphonedEntry siphon,
        IReadOnlyCollection<AbstractModel> modifiers) =>
        modifiers.Count == 0
            ? Task.CompletedTask
            : Dispatch<IModifySiphonCooldown>(choiceContext, siphon.Player.Creature.CombatState,
                l => l.AfterModifyingSiphonCooldown(choiceContext, siphon),
                modifiers.Contains);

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