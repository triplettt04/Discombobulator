using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class CooldownVar(decimal amount, CooldownType type = CooldownType.Current) : DynamicVar(Key, amount)
{
    public const string Key = "Cooldown";
    
    public CooldownType Type { get; } = type;
}