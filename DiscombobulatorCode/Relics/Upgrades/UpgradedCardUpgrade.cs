using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> A relic upgrade that makes the card the relic creates or plays come out Upgraded. </summary>
public interface IUpgradedCardUpgrade
{
    public const string UpgradedKey = "Upgraded";

    Type RelicType { get; }

    /// <summary> The relic's hook (method name) that creates or plays the card. </summary>
    string HookName { get; }
}

/// <summary>
/// "…and it's Upgraded": while <see cref="HookName"/> runs on an upgraded relic, the first card it adds to a pile or
/// auto-plays is Upgraded (see <see cref="UpgradedCardScope"/>). Text: <c>{Upgraded:cond:&gt;0?[gold]Upgraded[/gold] |}</c>.
/// </summary>
public abstract class UpgradedCardUpgrade<TRelic> : CustomRelicUpgrade<TRelic>, IUpgradedCardUpgrade where TRelic : RelicModel
{
    public Type RelicType => typeof(TRelic);

    public abstract string HookName { get; }

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(IUpgradedCardUpgrade.UpgradedKey, 0)];

    protected override void Apply(TRelic relic, int newLevel) => relic.DynamicVars[IUpgradedCardUpgrade.UpgradedKey].UpgradeValueBy(1);
}

/// <summary>
/// Upgrades the first card an upgraded relic's hook adds to a pile or auto-plays. The scope is an AsyncLocal so it
/// follows the hook across awaits; it's used once, so cards added by effects the first card triggers aren't affected.
/// </summary>
public static class UpgradedCardScope
{
    private sealed class Scope
    {
        public bool Used;
    }

    private static readonly AsyncLocal<Scope?> Current = new();

    [HarmonyPatch]
    internal static class HookPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            RelicUpgradeRegistry.All.OfType<IUpgradedCardUpgrade>()
                .Select(upgrade => AccessTools.Method(upgrade.RelicType, upgrade.HookName));

        private static void Prefix(RelicModel __instance, out Scope? __state)
        {
            __state = Current.Value;
            if (CustomRelicUpgrade.Value(__instance, IUpgradedCardUpgrade.UpgradedKey, 0) > 0)
                Current.Value = new Scope();
        }

        private static void Finalizer(Scope? __state) => Current.Value = __state;
    }

    [HarmonyPatch]
    internal static class CardPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            typeof(CardPileCmd).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name is nameof(CardPileCmd.Add) or nameof(CardPileCmd.AddGeneratedCardToCombat)
                    or nameof(CardPileCmd.AddGeneratedCardsToCombat))
                .Append(AccessTools.Method(typeof(CardCmd), nameof(CardCmd.AutoPlay)))
                .Where(m => m.GetParameters() is [{ ParameterType: var first }, ..] &&
                            (first == typeof(CardModel) || first == typeof(IEnumerable<CardModel>)));

        private static void Prefix(object[] __args)
        {
            if (Current.Value is not { Used: false } scope)
                return;
            scope.Used = true;

            switch (__args[0])
            {
                case CardModel card:
                    Upgrade(card);
                    break;
                case IEnumerable<CardModel> cards:
                    // Materialize so a lazy sequence isn't re-created after the cards were upgraded.
                    var list = cards.ToList();
                    list.ForEach(Upgrade);
                    __args[0] = list;
                    break;
            }
        }

        private static void Upgrade(CardModel card)
        {
            if (card.IsUpgradable)
                CardCmd.Upgrade(card, CardPreviewStyle.None);
        }
    }
}
