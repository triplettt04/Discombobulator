using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class OptionsVar(decimal amount) : DynamicVar(Key, amount)
{
    public const string Key = "Options";
}
