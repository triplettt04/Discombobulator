using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Uncommon;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Uncommon;

public class LoadedDiceSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<LoadedDice>()
), IModifyRerollOptions, IAfterRerolled
{
    /// <summary> Rerolls still to get the extra options. The orb only lives for one combat, so this resets each combat. </summary>
    private int _charges;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CardsVar(2),
        new OptionsVar(3)
    ];

    protected override bool IsScaling(DynamicVar dynamicVar) => dynamicVar.Name != OptionsVar.Key && base.IsScaling(dynamicVar);

    public override Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        _charges+=Amount(DynamicVars.Cards);
        return Task.CompletedTask;
    }

    public int ModifyRerollOptions(Player player, CardModel card, int options) =>
        player == Owner && _charges > 0 ? Math.Max(options, DynamicVars[OptionsVar.Key].IntValue) : options;

    public Task AfterRerolled(PlayerChoiceContext choiceContext, RerolledEntry reroll)
    {
        if (reroll.Player == Owner && _charges > 0)
            _charges--;
        return Task.CompletedTask;
    }
}