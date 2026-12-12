using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Random;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Lets a merchant scene animated by an AnimationPlayer (ours: scenes/merchant/discombobulator_merchant.tscn) run
/// in the shop. NMerchantCharacter._Ready and PlayAnimation assume the first child is a SpineSprite and throw
/// ("Expected BoundObject to be a SpineSprite") otherwise. BaseLib's MerchantCharacterAnimPatch is meant to skip
/// them, but only for nodes flagged as created from its factory, and scenes it converts on Instantiate (how a
/// CustomMerchantAnimPath scene is loaded) never get that flag. So skip them here for any non-Spine first child, and
/// play the animation through the scene's AnimationPlayer instead. Spine merchants are left alone.
/// </summary>
[HarmonyPatch(typeof(NMerchantCharacter))]
public static class MerchantCharacterNonSpinePatch
{
    [HarmonyPatch(nameof(NMerchantCharacter._Ready))]
    [HarmonyPrefix]
    public static bool ReadyPrefix(NMerchantCharacter __instance)
    {
        if (IsSpine(__instance))
            return true;
        Play(__instance, "relaxed_loop", loop: true);
        return false;
    }

    [HarmonyPatch(nameof(NMerchantCharacter.PlayAnimation))]
    [HarmonyPrefix]
    public static bool PlayAnimationPrefix(NMerchantCharacter __instance, string anim, bool loop)
    {
        if (IsSpine(__instance))
            return true;
        Play(__instance, anim, loop);
        return false;
    }

    private static bool IsSpine(Node merchant) =>
        merchant.GetChildCount() > 0 && merchant.GetChild(0).GetClass() == MegaSprite.spineClassName;

    private static void Play(Node merchant, string anim, bool loop)
    {
        var player = merchant.FindChildren("*", nameof(AnimationPlayer), true, false);
        if (player.Count == 0 || player[0] is not AnimationPlayer ap || !ap.HasAnimation(anim))
            return;
        ap.Play(anim);
        // as the game does for Spine merchants: start loops at a random point so players in a group don't idle in sync
        if (loop)
            ap.Seek(ap.CurrentAnimationLength * Rng.Chaotic.NextFloat(), true);
    }
}
