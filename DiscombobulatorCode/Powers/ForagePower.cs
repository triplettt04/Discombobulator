using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class ForagePower() : DiscombobulatorPower, IAfterSiphoned
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    public static string Name => "ForagePower";

    public async Task AfterSiphoned(PlayerChoiceContext choiceContext, SiphonedEntry siphon)
    {
        if (siphon.Player == Owner.Player)
            await CardPileCmd.Draw(choiceContext, Amount, Owner.Player);
    }
}