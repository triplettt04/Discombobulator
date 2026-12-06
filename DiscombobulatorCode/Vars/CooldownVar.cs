using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Vars;

public class CooldownVar(decimal amount, CooldownType type = CooldownType.Current) : DynamicVar(Key, amount)
{
    public const string Key = "Cooldown";
    
    public CooldownType Type { get; } = type;
}