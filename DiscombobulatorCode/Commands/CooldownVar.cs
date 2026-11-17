using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class CooldownVar : DynamicVar
{
    public const string Key = "Cooldown";

    public CooldownVar(decimal amount) : base(Key, amount)
    {
        this.WithTooltip();
        this.WithTooltip("SIPHON"); //TODO: Check if this double counts Siphon tooltip
    }
}