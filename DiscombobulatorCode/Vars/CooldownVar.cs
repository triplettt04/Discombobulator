using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Vars;

public class CooldownVar(decimal amount, CooldownType type = CooldownType.Current, bool increases = false) : DynamicVar(Key, amount)
{
    public const string Key = "Cooldown";
    
    public CooldownType Type { get; } = type;

    public bool Increases { get; } = increases;
}