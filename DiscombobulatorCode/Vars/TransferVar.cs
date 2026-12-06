using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Vars;

public class TransferVar(decimal transferAmount) : DynamicVar("Transfer", transferAmount)
{
    public const string Key = "Transfer";
}