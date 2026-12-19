using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class JeweledMaskSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<JeweledMask>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var cards = PileType.Draw.GetPile(Owner).Cards
            .Where(c => c.Type == CardType.Power && !c.Keywords.Contains(CardKeyword.Unplayable))
            .ToList();
        if (cards.Count == 0)
            return;
        var card = UpgradeIfRelicUpgraded(Owner.RunState.Rng.CombatCardSelection.NextItem(cards)!);
        var enemy = card.TargetType == TargetType.AnyEnemy
            ? Owner.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies)
            : null;
        await CardCmd.AutoPlay(choiceContext, card, enemy, AutoPlayType.Default, false, false);
    }

    protected override void OnUpgrade() { }
}
