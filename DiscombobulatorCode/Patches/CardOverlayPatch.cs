using Discombobulator.DiscombobulatorCode.Nodes;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Gives every card node the mod's card markers when its overlay is (re)loaded, which happens whenever the node gets a
/// new model (including pooled nodes being reused): the <see cref="RerollOverlay"/> die and the
/// <see cref="CardValueTabs"/> Damage/Block tabs. Each marker shows or hides itself for the card's current state.
/// </summary>
[HarmonyPatch(typeof(NCard), "ReloadOverlay")]
public static class CardOverlayPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        RerollOverlay.Attach(__instance);
        CardValueTabs.Attach(__instance);
    }
}

/// <summary>
/// Refreshes the markers whenever the card refreshes its text, so they always agree with it.
/// </summary>
[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
public static class CardOverlayVisualsPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        RerollOverlay.OnVisualsUpdated(__instance);
        CardValueTabs.OnVisualsUpdated(__instance);
    }
}

/// <summary>
/// Re-stacks the <see cref="CardValueTabs"/> whenever the enchantment tab is shown, hidden or moved for a star cost.
/// </summary>
[HarmonyPatch(typeof(NCard), "UpdateEnchantmentVisuals")]
public static class CardTabsLayoutPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCard __instance) => CardValueTabs.OnEnchantmentVisualsUpdated(__instance);
}

// /// <summary>
// /// Base-game fix: NCard moves the enchantment tab 45px up on cards without a star cost, but not the
// /// EnchantmentVfxOverride that stands in for it during the enchant animation (NCardEnchantVfx). The animation
// /// then plays 45px below where the tab ends up. Centre the override on the tab (as it is in card.tscn).
// /// Computed only from where the tab is now, so if the game fixes this itself, the patch changes nothing.
// /// </summary>
// [HarmonyPatch(typeof(NCard), "UpdateEnchantmentVisuals")]
// public static class EnchantmentVfxPositionPatch
// {
//     [HarmonyPostfix]
//     public static void Postfix(NCard __instance)
//     {
//         if (__instance.EnchantmentVfxOverride is not { } vfx || !GodotObject.IsInstanceValid(vfx) ||
//             __instance.EnchantmentTab is not { } tab || !GodotObject.IsInstanceValid(tab))
//             return;
//
//         vfx.Position = tab.Position + (tab.Size - vfx.Size) / 2;
//     }
// }
