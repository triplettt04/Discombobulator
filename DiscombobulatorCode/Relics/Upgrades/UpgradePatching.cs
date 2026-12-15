using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// Helpers for the Harmony patches that make base-game relics read their upgraded numbers. Prefer these targeted
/// patches over replacing a hook with a copy: the base code keeps running, so a game update changes upgraded and
/// un-upgraded relics alike, and a transpiler that no longer matches logs a warning.
/// </summary>
public static class UpgradePatching
{
    /// <summary>
    /// Transpiler helper: replaces every load of each int constant with a call to its getter (a static method taking
    /// the patched method's relic), so the getter supplies the value. Decimal literals (<c>ldc.i4 n; newobj decimal</c>)
    /// are left alone. Logs a warning unless exactly <paramref name="expected"/> loads matched (the base game changed).
    /// </summary>
    public static IEnumerable<CodeInstruction> ReplaceConstants(IEnumerable<CodeInstruction> instructions,
        MethodBase original, int expected, params (int Constant, MethodInfo Getter)[] replacements)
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
                i = ReplaceWithGetter(list, i, original, getter);
                replaced++;
                break;
            }
        }

        WarnIfUnexpected(replaced, expected, original);
        return list;
    }

    /// <summary>
    /// Transpiler helper: replaces the int constant loaded right after each call to <paramref name="call"/> with
    /// <paramref name="getter"/>(relic), e.g. the 1 in <c>TurnNumber &gt; 1</c>. Narrower than
    /// <see cref="ReplaceConstants"/> for small constants that also appear elsewhere in the method.
    /// </summary>
    public static IEnumerable<CodeInstruction> ReplaceConstantAfterCall(IEnumerable<CodeInstruction> instructions,
        MethodBase original, int expected, MethodInfo call, int constant, MethodInfo getter)
    {
        var list = instructions.ToList();
        int replaced = 0;
        for (int i = 1; i < list.Count; i++)
        {
            if (!list[i - 1].Calls(call) || !list[i].LoadsConstant(constant) || IsDecimalLiteral(list, i))
                continue;
            i = ReplaceWithGetter(list, i, original, getter);
            replaced++;
        }

        WarnIfUnexpected(replaced, expected, original);
        return list;
    }

    /// <summary>
    /// Transpiler helper: passes the result of each call to <paramref name="call"/> through
    /// <paramref name="adjust"/>(result, relic), e.g. adding a bonus to <c>TurnNumber</c>.
    /// </summary>
    public static IEnumerable<CodeInstruction> AdjustCallResult(IEnumerable<CodeInstruction> instructions,
        MethodBase original, int expected, MethodInfo call, MethodInfo adjust)
    {
        var list = instructions.ToList();
        int adjusted = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (!list[i].Calls(call))
                continue;
            var inserted = LoadRelic(original).Append(new CodeInstruction(OpCodes.Call, adjust)).ToList();
            list.InsertRange(i + 1, inserted);
            i += inserted.Count;
            adjusted++;
        }

        WarnIfUnexpected(adjusted, expected, original);
        return list;
    }

    /// <summary>
    /// Binds a private base-game member on first use. If the game renamed it, logs once and gives null, so only the
    /// upgrade that needs it stops working instead of the base relic.
    /// </summary>
    public static Lazy<T?> Bind<T>(string member, Func<T?> bind) where T : class => new(() =>
    {
        try
        {
            if (bind() is { } bound)
                return bound;
        }
        catch (Exception)
        {
            // Reported below.
        }
        MainFile.Logger.Warn($"Relic upgrade couldn't find {member}; the base game may have changed.");
        return null;
    });

    /// <summary> RestSiteOption's private Owner. </summary>
    public static readonly Lazy<Func<RestSiteOption, Player>?> RestSiteOwner = Bind("RestSiteOption.Owner", () =>
        AccessTools.MethodDelegate<Func<RestSiteOption, Player>>(AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner")));

    /// <summary> The MoveNext of an async method's state machine, where its body lives (the target for a transpiler). </summary>
    public static MethodInfo AsyncMoveNext(MethodInfo asyncMethod) =>
        asyncMethod.GetCustomAttribute<AsyncStateMachineAttribute>() is { StateMachineType: { } type }
            ? AccessTools.Method(type, "MoveNext")
            : throw new ArgumentException($"{asyncMethod.DeclaringType?.Name}.{asyncMethod.Name} isn't async.");

    /// <summary> Runs <paramref name="after"/> once <paramref name="original"/> finishes, for postfixes on async hooks. </summary>
    public static async Task Then(Task original, Func<Task> after)
    {
        await original;
        await after();
    }

    /// <summary>
    /// Loads the patched method's relic: <c>this</c>, or for an async state machine's MoveNext, its captured
    /// <c>&lt;&gt;4__this</c>.
    /// </summary>
    private static IEnumerable<CodeInstruction> LoadRelic(MethodBase original)
    {
        yield return new CodeInstruction(OpCodes.Ldarg_0);
        if (original.Name == "MoveNext" && original.DeclaringType is { } stateMachine &&
            AccessTools.Field(stateMachine, "<>4__this") is { } self)
            yield return new CodeInstruction(OpCodes.Ldfld, self);
    }

    /// <summary> Replaces the instruction at <paramref name="index"/> with a getter call; returns the call's new index. </summary>
    private static int ReplaceWithGetter(List<CodeInstruction> list, int index, MethodBase original, MethodInfo getter)
    {
        var load = LoadRelic(original).ToList();
        load[0].MoveLabelsFrom(list[index]).MoveBlocksFrom(list[index]);
        list[index] = new CodeInstruction(OpCodes.Call, getter);
        list.InsertRange(index, load);
        return index + load.Count;
    }

    private static bool IsDecimalLiteral(List<CodeInstruction> list, int index) =>
        index + 1 < list.Count && list[index + 1].opcode == OpCodes.Newobj &&
        list[index + 1].operand is ConstructorInfo { DeclaringType: var type } && type == typeof(decimal);

    private static void WarnIfUnexpected(int count, int expected, MethodBase original)
    {
        if (count != expected)
            MainFile.Logger.Warn($"Relic upgrade patch matched {count} of {expected} expected places in " +
                                 $"{original.DeclaringType?.Name}.{original.Name}; the base game may have changed.");
    }
}

/// <summary>
/// Marks code running inside a relic's hook, across awaits, so a patch elsewhere (on a factory or command the hook
/// calls) can tell it's working for that relic. Enter it in the hook's prefix (keep the result as <c>__state</c>) and
/// exit it in a finalizer.
/// </summary>
public sealed class HookScope<T> where T : class
{
    private readonly AsyncLocal<T?> _current = new();

    /// <summary> The innermost scope's value, or null outside the hook. </summary>
    public T? Current => _current.Value;

    /// <summary> Starts a scope; returns the outer value to pass to <see cref="Exit"/>. </summary>
    public T? Enter(T value)
    {
        var outer = _current.Value;
        _current.Value = value;
        return outer;
    }

    public void Exit(T? outer) => _current.Value = outer;
}
