using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class ToyBoxSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<ToyBox>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    private List<RelicModel>? _unmelted;

    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var relic = Owner.Relics.LastOrDefault(r => r.IsMelted);
        if (relic == null)
            return Task.CompletedTask;

        relic.IsMelted = false;
        relic.Status = RelicStatus.Normal;
        if (relic.ShouldFlashOnPlayer)
            relic.Flashed += Owner.OnRelicFlashed;

        var holder = NRun.Instance?.GlobalUi.RelicInventory.RelicNodes.FirstOrDefault(h => h.Relic.Model == relic);
        if (holder != null)
            holder.Relic.Icon.SelfModulate = Colors.White;

        relic.Flash();
        (_unmelted ??= []).Add(relic);
        return Task.CompletedTask;
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (_unmelted == null)
            return;

        foreach (var relic in _unmelted.Where(r => !r.IsMelted && Owner.Relics.Contains(r)))
            await RelicCmd.Melt(relic);
        _unmelted = null;
    }

    protected override void OnUpgrade() => DynamicVars[MaxCooldownKey].UpgradeValueBy(-1);
}
