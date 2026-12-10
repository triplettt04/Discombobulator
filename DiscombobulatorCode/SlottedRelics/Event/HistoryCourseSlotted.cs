using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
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
        var last = LastAttack(Owner);
        if (last == null)
            return;
        var copy = last.CreateClone();
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
        var enemy = copy.TargetType == TargetType.AnyEnemy
            ? Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies)
            : null;
        await CardCmd.AutoPlay(choiceContext, copy, enemy, AutoPlayType.Default, false, false);
    }

    private static CardModel? LastAttack(Player player) => CombatManager.Instance.History.CardPlaysFinished
        .LastOrDefault(e => e.CardPlay.Player == player && e.CardPlay.Card.Type == CardType.Attack)
        ?.CardPlay.Card;

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        var last = LastAttack(player);
        preview.Add("HasAttack", last != null);
        preview.Add("Attack", last?.Title ?? "");
        return true;
    }
}
