using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class EnchantmentVar<T>(decimal amount) : DynamicVar(Key, amount) where T : EnchantmentModel
{
    public static string Key => typeof(T).Name;
}
