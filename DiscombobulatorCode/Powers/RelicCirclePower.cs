using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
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

    private int _count = 0;
    public override int DisplayAmount => Amount - _count;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Cooldown)
    ];

    public int ModifySiphonCooldown(SiphonedEntry siphon, int cooldown)
    {
        if (siphon.Player != Owner.Player || _count >= Amount)
            return cooldown;

        _count++;
        InvokeDisplayAmountChanged();
        return 0;
    }

    public Task AfterModifyingSiphonCooldown(PlayerChoiceContext choiceContext, SiphonedEntry siphon)
    {
        Flash();
        return Task.CompletedTask;
    }
    
    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        _count = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }
}
