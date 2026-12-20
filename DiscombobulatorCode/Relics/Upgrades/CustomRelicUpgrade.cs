using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// A hand-picked upgrade for a relic in its relic (unslotted) form, mainly for base-game and other mods' relics we
/// can't edit. Subclass <see cref="CustomRelicUpgrade{TRelic}"/>; every concrete subclass in this assembly is found by
/// <see cref="RelicUpgradeRegistry"/>. Mod relics can implement <see cref="IUpgradableRelic"/> instead.
/// Relics with neither fall back to their slotted variant's <see cref="SlottedRelics.DiscombobulatorSlottedRelic.UpgradeRelic"/>.
/// <para>Authoring patterns:</para>
/// <list type="number">
/// <item><b>Existing vars</b>: change them in <c>Apply</c>, e.g. <c>relic.DynamicVars.Block.UpgradeValueBy(4)</c>.
/// The description updates by itself.</item>
/// <item><b>Hardcoded numbers</b> (relics with no vars, e.g. Pen Nib's 10): add a var in <see cref="ExtraVars"/>
/// at the base-game value, change it in <c>Apply</c>, and add a nested <c>[HarmonyPatch]</c> class in the same file
/// that replaces the constant with <see cref="Value"/> (a postfix, <see cref="UpgradePatching.ReplaceConstants"/>, or
/// <see cref="UpgradePatching.Then"/> for async hooks). Then override the base game's <c>"&lt;RELIC_ID&gt;.description"</c>
/// in <c>localization/eng/relics.json</c> with the var in place of the number (mod text replaces base text), so it
/// reads correctly at every level. Extra vars exist on every instance, canonical included, at the base-game value.</item>
/// <item><b>Different wording when upgraded</b> (an effect, not a number, changes): add
/// <c>"&lt;RELIC_ID&gt;.upgradedDescription"</c> instead. It replaces the description only while upgraded.</item>
/// <item><b>One-time effect when upgraded</b>: override <c>OnUpgraded</c>, and describe it in
/// <c>"&lt;RELIC_ID&gt;.upgradeEffect"</c>, which the upgrade preview
/// shows after "Upon upgrade, " as the last line of the relic's tip (so start it in lower case). Once the effect has
/// run, the relic's description keeps that line in normal colours (see <see cref="AppliedEffectText"/>).</item>
/// </list>
/// </summary>
public abstract class CustomRelicUpgrade
{
    public const string UpgradedDescriptionSuffix = ".upgradedDescription";
    public const string UpgradeEffectSuffix = ".upgradeEffect";
    public const string UpgradeEffectAppliedSuffix = ".upgradeEffectApplied";

    public abstract ModelId RelicId { get; }

    public virtual int MaxLevel => 1;

    /// <summary>
    /// Vars added to the relic's DynamicVarSet when it's created, at their un-upgraded value. Return new instances on
    /// every call. Patches read them back with <see cref="Value"/>.
    /// </summary>
    public virtual IEnumerable<DynamicVar> ExtraVars => [];

    /// <summary> Base-game vars this upgrade changes; <see cref="RelicUpgradeRegistry"/> warns at startup if one is missing. </summary>
    public virtual IEnumerable<string> RequiredVars => [];

    /// <summary> Applies one upgrade level (<paramref name="newLevel"/> is the level being reached). Change DynamicVars here. </summary>
    public virtual void Apply(RelicModel relic, int newLevel) { }

    /// <summary>
    /// A one-time effect when an owned relic is upgraded during the run (Merchant service, Tinkerer's Pouch…), after
    /// <see cref="Apply"/>. Unlike <c>Apply</c>, it doesn't run again on load, and not for relics upgraded before
    /// they're owned (Black Star+, Shovel+). For a slotted relic it waits until the relic is unslotted. It may open screens; see <see cref="RelicUpgrades.RunUpgradeEffects(RelicModel)"/>
    /// for when it runs.
    /// </summary>
    public virtual Task OnUpgraded(RelicModel relic, int newLevel) => Task.CompletedTask;

    /// <summary>
    /// What <see cref="OnUpgraded"/> would do to <paramref name="relic"/> right now, for the upgrade preview:
    /// "&lt;RELIC_ID&gt;.upgradeEffect" by default, or null to show nothing. Return null when it would do nothing.
    /// For a slotted relic, <paramref name="relic"/> is a fresh copy, like the one it's unslotted as.
    /// </summary>
    public virtual LocString? UpgradeEffectText(RelicModel relic) =>
        LocString.GetIfExists("relics", RelicId.Entry + UpgradeEffectSuffix);

    /// <summary>
    /// What <see cref="OnUpgraded"/> did, for the line an upgraded relic keeps under its description once the effect
    /// has run (only effects that had <see cref="UpgradeEffectText"/> when they ran). Must not depend on whether the
    /// effect could still do something now. "&lt;RELIC_ID&gt;.upgradeEffectApplied" if it exists (for text that
    /// names something only known at the time), else <see cref="UpgradeEffectText"/>; override that check away
    /// where <see cref="UpgradeEffectText"/> returns null once the effect is used up.
    /// </summary>
    public virtual LocString? AppliedEffectText(RelicModel relic) =>
        LocString.GetIfExists("relics", RelicId.Entry + UpgradeEffectAppliedSuffix) ?? UpgradeEffectText(relic);

    /// <summary>
    /// Makes the preview's display copy read as it will after <see cref="OnUpgraded"/>, for effects that change the
    /// relic's own description (a Tea's combat counter). Must only change <paramref name="copy"/>.
    /// </summary>
    public virtual void ApplyEffectToPreview(RelicModel copy) { }

    /// <summary>
    /// A line added under the relic's own description while upgraded, for upgrades that add an effect rather than
    /// change one. It can use the relic's vars, extra vars included. Prefer this to a whole "upgradedDescription",
    /// which has to copy the base text.
    /// </summary>
    public virtual LocString? UpgradedLine(RelicModel relic) => null;

    /// <summary> Whether "&lt;RELIC_ID&gt;.upgradedDescription" replaces the description while upgraded (if the key exists). </summary>
    public virtual bool UseUpgradedDescription => true;

    /// <summary> The relic's saved upgrade level. </summary>
    public static int Level(RelicModel relic) => RelicUpgrades.GetLevel(relic);

    /// <summary> A var's current value, or <paramref name="fallback"/> (the base-game constant) if the relic doesn't have it. </summary>
    public static decimal Value(RelicModel relic, string key, decimal fallback) =>
        relic.DynamicVars.TryGetValue(key, out var dynamicVar) ? dynamicVar.BaseValue : fallback;

    /// <inheritdoc cref="Value"/>
    public static int IntValue(RelicModel relic, string key, int fallback) => (int)Value(relic, key, fallback);
}

/// <summary> A <see cref="CustomRelicUpgrade"/> for <typeparamref name="TRelic"/>. </summary>
public abstract class CustomRelicUpgrade<TRelic> : CustomRelicUpgrade where TRelic : RelicModel
{
    public override ModelId RelicId => ModelDb.GetId<TRelic>();

    public sealed override void Apply(RelicModel relic, int newLevel) => Apply((TRelic)relic, newLevel);

    /// <inheritdoc cref="CustomRelicUpgrade.Apply(RelicModel, int)"/>
    protected virtual void Apply(TRelic relic, int newLevel) { }

    public sealed override Task OnUpgraded(RelicModel relic, int newLevel) => OnUpgraded((TRelic)relic, newLevel);

    /// <inheritdoc cref="CustomRelicUpgrade.OnUpgraded(RelicModel, int)"/>
    protected virtual Task OnUpgraded(TRelic relic, int newLevel) => Task.CompletedTask;

    public sealed override void ApplyEffectToPreview(RelicModel copy) => ApplyEffectToPreview((TRelic)copy);

    /// <inheritdoc cref="CustomRelicUpgrade.ApplyEffectToPreview(RelicModel)"/>
    protected virtual void ApplyEffectToPreview(TRelic copy) { }

    public sealed override LocString? UpgradeEffectText(RelicModel relic) => UpgradeEffectText((TRelic)relic);

    /// <inheritdoc cref="CustomRelicUpgrade.UpgradeEffectText(RelicModel)"/>
    protected virtual LocString? UpgradeEffectText(TRelic relic) => base.UpgradeEffectText(relic);

    public sealed override LocString? AppliedEffectText(RelicModel relic) => AppliedEffectText((TRelic)relic);

    /// <inheritdoc cref="CustomRelicUpgrade.AppliedEffectText(RelicModel)"/>
    protected virtual LocString? AppliedEffectText(TRelic relic) => base.AppliedEffectText(relic);
}
