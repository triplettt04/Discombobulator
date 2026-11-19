using Discombobulator.DiscombobulatorCode.Commands;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Patches;

/// <summary>
/// Apply Rigged System to Reroll cards as soon as they're created in combat (potions, Reroll choices, etc.),
/// so the rigged rarity already shows on choice screens before the card is added to a pile.
/// Runs on every client at the same point, so the rarity roll stays in sync.
/// </summary>
[HarmonyPatch(typeof(CombatState), nameof(CombatState.CreateCard), [typeof(CardModel), typeof(MegaCrit.Sts2.Core.Entities.Players.Player)])]
public static class RiggedSystemCreateCardPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel __result) => RerollCmd.ApplyRigging(__result);
}
