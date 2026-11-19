using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class TinkererFormPower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    public static string Name => "TinkererFormPower";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner))
            return;
        Flash();

        await SiphonCmd.CooldownAll(Amount, CooldownType.Current, Owner.Player);

        await SiphonCmd.Siphon(
            1, 
            new HookPlayerChoiceContext(Owner.Player, Owner.Player.NetId, GameActionType.Combat),
            Owner.Player, this);
    }
}