using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Vars;

public static class DiscombobulatorVarExtensions
{
    public static CooldownVar Cooldown(this DynamicVarSet vars) => (CooldownVar)vars[CooldownVar.Key];
    public static SiphonVar Siphon(this DynamicVarSet vars) => (SiphonVar)vars[SiphonVar.Key];
    public static TransferVar Transfer(this DynamicVarSet vars) => (TransferVar)vars[TransferVar.Key];
    public static PotionsVar Potions(this DynamicVarSet vars) => (PotionsVar)vars[PotionsVar.Key];
    public static OptionsVar Options(this DynamicVarSet vars) => (OptionsVar)vars[OptionsVar.Key];
    public static PicksVar Picks(this DynamicVarSet vars) => (PicksVar)vars[PicksVar.Key];
    public static MultiplierVar Multiplier(this DynamicVarSet vars) => (MultiplierVar)vars[MultiplierVar.Key];

    public static EnchantmentVar<T> Enchantment<T>(this DynamicVarSet vars) where T : EnchantmentModel =>
        (EnchantmentVar<T>)vars[EnchantmentVar<T>.Key];
}
