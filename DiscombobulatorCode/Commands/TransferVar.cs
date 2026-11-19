using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class TransferVar : DynamicVar
{
    public const string Key = "Transfer";

    public TransferVar(decimal transferAmount) : base("Transfer", transferAmount)
    {
        this.WithTooltip();
    }
}