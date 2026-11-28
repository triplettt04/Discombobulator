using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class RelicCirclePower() : DiscombobulatorPower, IModifySiphonCooldown
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Name => "RelicCirclePower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Cooldown)
    ];

    public int ModifySiphonCooldown(SiphonedEntry siphon, int cooldown)
    {
        if (siphon.Player != Owner.Player)
            return cooldown;
        
        int rank = ModCombatHistory.Siphons(Owner.Player)
            .Where(e => e.HappenedThisTurn(CombatState))
            .TakeWhile(e => e != siphon)
            .Count() + 1;

        return rank <= Amount ? 0 : cooldown;
    }

    public Task AfterModifyingSiphonCooldown(PlayerChoiceContext choiceContext, SiphonedEntry siphon)
    {
        Flash();
        return Task.CompletedTask;
    }
}
