using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Vars;

/// <summary> Multiplies an existing amount (2 = double, 3 = triple). </summary>
public class MultiplierVar(decimal amount) : DynamicVar(Key, amount)
{
    public const string Key = "Multiplier";
}