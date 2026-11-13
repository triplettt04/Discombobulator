using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class SiphonVar : DynamicVar
{
    public const string Key = "Siphon";

    public SiphonVar(decimal amount) : base(Key, amount)
    {
        this.WithTooltip();
    }
}