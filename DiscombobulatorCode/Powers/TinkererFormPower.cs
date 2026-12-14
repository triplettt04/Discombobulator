using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class TinkererFormPower() : DiscombobulatorPower
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Name => "TinkererFormPower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Cooldown),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted)
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;

        // Breathing room after the previous start-of-turn effect, then show the cooldowns ticking down.
        await Cmd.CustomScaledWait(StartDelayFastSeconds, StartDelaySeconds);
        Flash();
        await SiphonCmd.CooldownAll(Amount, CooldownType.Current, player, this);
        await Cmd.CustomScaledWait(StartDelayFastSeconds, StartDelaySeconds);

        await SiphonCmd.Siphon(2, choiceContext, player, this);

        // Let the siphoned effect finish animating before the next start-of-turn action.
        await Cmd.CustomScaledWait(EndDelayFastSeconds, EndDelaySeconds);
    }

    private const float StartDelaySeconds = 0.4f;
    private const float StartDelayFastSeconds = 0.15f;
    private const float EndDelaySeconds = 0.5f;
    private const float EndDelayFastSeconds = 0.2f;
}
