using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Extensions;

public class TransferVar : DynamicVar
{
    public const string Key = "Transfer";

    public List<(decimal transfer, bool isDamage)> ActualTransfers = new();

    public TransferVar(decimal transferAmount) : base("Transfer", transferAmount)
    {
        this.WithTooltip();
    }
}