using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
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

    // AfterPlayerTurnStart supplies a choice context the game has wired up, which the Siphon pick prompt needs.
    // A hand-made HookPlayerChoiceContext never gets its task assigned, so the prompt stalls before it appears.
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;
        Flash();

        await SiphonCmd.CooldownAll(Amount, CooldownType.Current, player);
        await SiphonCmd.Siphon(1, choiceContext, player, this);
    }
}
