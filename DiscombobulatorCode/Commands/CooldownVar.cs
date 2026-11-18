using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class CooldownVar : DynamicVar
{
    public const string Key = "Cooldown";
    
    public CooldownType Type { get; }

    public CooldownVar(decimal amount, CooldownType type = CooldownType.Current) : base(Key, amount)
    {
        Type = type;
        this.WithTooltip();
        this.WithTooltip("DISCOMBOBULATOR-SIPHON"); //TODO: Check if this double counts Siphon tooltip
    }
}