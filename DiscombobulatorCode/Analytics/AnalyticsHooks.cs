using BaseLib.Abstracts;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary> Combat counters for run analytics: card plays, per-fight Siphon and Reroll volumes, Herbs and Mushrooms. </summary>
public sealed class AnalyticsCombatHooks() : CustomSingletonModel(HookType.Combat)
{
    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is { Owner: { } player } card)
            ModAnalytics.CardPlayed(player, card);
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0 || power.Owner is not { } target)
            return Task.CompletedTask;
        var key = power switch
        {
            MushroomPower p => p.AnalyticsKey,
            HerbPower p => p.AnalyticsKey,
            _ => null,
        };
        // Credited to whoever applied it (whose pool it rolls from); else to the player or pet owner it went on
        var credited = applier ?? target;
        if (key != null && (credited.Player ?? credited.PetOwner) is { } player)
            ModAnalytics.RollingApplied(player, key, target, (int)amount, (AbstractModel?)cardSource ?? choiceContext.LastInvolvedModel);
        return Task.CompletedTask;
    }

    // Runs after every power's AfterAutoPrePlayPhaseEnteredEarly, where Herbs and Mushrooms trigger
    public override Task AfterAutoPrePlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        ModAnalytics.TurnStartEnded(player);
        return Task.CompletedTask;
    }

    // Runs before the game clears the combat history
    public override Task AfterCombatEnd(CombatRoom room)
    {
        ModAnalytics.FightEnded(room.CombatState.Players);
        return Task.CompletedTask;
    }

    // A lost fight ends without AfterCombatEnd
    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!wasRemovalPrevented && creature.IsPlayer && creature.CombatState is { } combat
            && combat.Players.All(p => p.Creature.IsDead))
            ModAnalytics.FightEnded(combat.Players);
        return Task.CompletedTask;
    }
}

/// <summary> Run counters for analytics: floors each relic spends slotted (its exposure). </summary>
public sealed class AnalyticsRunHooks() : CustomSingletonModel(HookType.Run)
{
    public override Task AfterRoomEntered(AbstractRoom room)
    {
        if (RunManager.Instance.State is { } runState)
            ModAnalytics.FloorEntered(runState);
        return Task.CompletedTask;
    }
}
