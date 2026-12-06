using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Relics.Event;

public class GreaseCan() : DiscombobulatorRelic, IModifySiphonCooldown
{
    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CooldownVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Cooldown)
    ];

    private bool IsFirstSiphonThisTurn(SiphonedEntry siphon) =>
        ModCombatHistory.Siphons(Owner).FirstOrDefault(e => e.HappenedThisTurn(Owner.Creature.CombatState)) == siphon;

    public int ModifySiphonCooldown(SiphonedEntry siphon, int cooldown) =>
        siphon.Player == Owner && IsFirstSiphonThisTurn(siphon)
            ? cooldown - DynamicVars.Cooldown().IntValue
            : cooldown;

    public Task AfterModifyingSiphonCooldown(PlayerChoiceContext choiceContext, SiphonedEntry siphon)
    {
        Flash();
        return Task.CompletedTask;
    }
}