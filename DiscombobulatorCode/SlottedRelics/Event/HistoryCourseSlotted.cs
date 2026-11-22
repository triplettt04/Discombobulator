using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class HistoryCourseSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<HistoryCourse>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var last = CombatManager.Instance.History.CardPlaysFinished
            .LastOrDefault(e => e.CardPlay.Player == Owner && e.CardPlay.Card.Type == CardType.Attack);
        if (last == null)
            return;
        var copy = last.CardPlay.Card.CreateClone();
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
        var enemy = copy.TargetType == TargetType.AnyEnemy
            ? Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies)
            : null;
        await CardCmd.AutoPlay(choiceContext, copy, enemy, AutoPlayType.Default, false, false);
    }
}
