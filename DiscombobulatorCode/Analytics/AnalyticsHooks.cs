using BaseLib.Abstracts;
using Discombobulator.DiscombobulatorCode.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary> Combat counters for run analytics: mod card plays and per-fight Siphon and Reroll volumes. </summary>
public sealed class AnalyticsCombatHooks() : CustomSingletonModel(HookType.Combat)
{
    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is DiscombobulatorCard { Owner: { } player } card)
            ModAnalytics.CardPlayed(player, card);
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
