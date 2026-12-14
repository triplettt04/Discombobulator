using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Helpers for the Harmony patches that make base-game relics read their upgraded numbers. </summary>
public static class UpgradePatching
{
    /// <summary>
    /// Transpiler helper: replaces every load of each int constant with <c>ldarg.0; call getter</c>, so the getter (a
    /// static method taking the patched method's instance) supplies the value. Decimal literals
    /// (<c>ldc.i4 n; newobj decimal</c>) are left alone. Logs a warning if nothing matched, which means the base game
    /// changed.
    /// </summary>
    public static IEnumerable<CodeInstruction> ReplaceConstants(IEnumerable<CodeInstruction> instructions,
        MethodBase original, params (int Constant, MethodInfo Getter)[] replacements)
    {
        var list = instructions.ToList();
        int replaced = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (IsDecimalLiteral(list, i))
                continue;

            foreach (var (constant, getter) in replacements)
            {
                if (!list[i].LoadsConstant(constant))
                    continue;

                var load = new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(list[i]).MoveBlocksFrom(list[i]);
                list[i] = new CodeInstruction(OpCodes.Call, getter);
                list.Insert(i, load);
                i++;
                replaced++;
                break;
            }
        }

        if (replaced == 0)
            MainFile.Logger.Warn($"Relic upgrade patch replaced nothing in {original.DeclaringType?.Name}.{original.Name}.");
        return list;
    }

    private static bool IsDecimalLiteral(List<CodeInstruction> list, int index) =>
        index + 1 < list.Count && list[index + 1].opcode == OpCodes.Newobj &&
        list[index + 1].operand is ConstructorInfo { DeclaringType: var type } && type == typeof(decimal);

    /// <summary> Runs <paramref name="after"/> once <paramref name="original"/> finishes, for postfixes on async hooks. </summary>
    public static async Task Then(Task original, Func<Task> after)
    {
        await original;
        await after();
    }
}
