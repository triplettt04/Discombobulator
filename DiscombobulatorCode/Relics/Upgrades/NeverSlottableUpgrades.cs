using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

// Relics that can never be slotted, so they have no automatic upgrade: each is hand-picked here.

// ---- Starter relics (and their Ancient versions) ----

public class BurningBloodUpgrade : VarChangeUpgrade<BurningBlood>
{
    protected override (string Key, int Change)[] Changes => [(HealVar.defaultName, 2)];
}

public class BlackBloodUpgrade : VarChangeUpgrade<BlackBlood>
{
    protected override (string Key, int Change)[] Changes => [(HealVar.defaultName, 3)];
}

public class RingOfTheSnakeUpgrade : VarChangeUpgrade<RingOfTheSnake>
{
    protected override (string Key, int Change)[] Changes => [(CardsVar.defaultName, 1)];
}

/// <summary> Draws extra cards on the first 4 turns instead of 3. </summary>
public class RingOfTheDrakeUpgrade : VarChangeUpgrade<RingOfTheDrake>
{
    protected override (string Key, int Change)[] Changes => [("Turns", 1)];
}

public class CrackedCoreUpgrade : VarChangeUpgrade<CrackedCore>
{
    protected override (string Key, int Change)[] Changes => [("Lightning", 1)];
}

public class InfusedCoreUpgrade : VarChangeUpgrade<InfusedCore>
{
    protected override (string Key, int Change)[] Changes => [("ExtraDamage", 1)];
}

public class BoundPhylacteryUpgrade : VarChangeUpgrade<BoundPhylactery>
{
    protected override (string Key, int Change)[] Changes => [(SummonVar.defaultName, 1)];
}

public class PhylacteryUnboundUpgrade : VarChangeUpgrade<PhylacteryUnbound>
{
    protected override (string Key, int Change)[] Changes => [("StartOfCombat", 2), ("StartOfTurn", 1)];
}

public class DivineRightUpgrade : VarChangeUpgrade<DivineRight>
{
    protected override (string Key, int Change)[] Changes => [(StarsVar.defaultName, 1)];
}

public class DivineDestinyUpgrade : VarChangeUpgrade<DivineDestiny>
{
    protected override (string Key, int Change)[] Changes => [(StarsVar.defaultName, 2)];
}

public class SongBowUpgrade : VarChangeUpgrade<SongBow>
{
    protected override (string Key, int Change)[] Changes => [("AimPower", 2)];
}

public class StorytellerUpgrade : VarChangeUpgrade<Storyteller>
{
    protected override (string Key, int Change)[] Changes => [("AimPower", 3), ("EndOfTurnAim", 1)];
}

// ---- Ancient ----

/// <summary> One upgrade: Upgrades the Ancient card it Transformed your starter card into. </summary>
public class ArchaicToothUpgrade : CustomRelicUpgrade<ArchaicTooth>
{
    protected override Task OnUpgraded(ArchaicTooth relic, int newLevel)
    {
        if (relic.AncientCard == null)
            return Task.CompletedTask;
        var ancientId = CardModel.FromSerializable(relic.AncientCard).Id;
        var card = PileType.Deck.GetPile(relic.Owner).Cards.FirstOrDefault(c => c.Id == ancientId && c.IsUpgradable);
        if (card != null)
        {
            relic.Flash();
            CardCmd.Upgrade([card], CardPreviewStyle.HorizontalLayout);
        }
        return Task.CompletedTask;
    }
}

/// <summary> One upgrade: upgrades the Ancient starter relic it gave you, if that relic can still be upgraded. </summary>
public class TouchOfOrobasUpgrade : CustomRelicUpgrade<TouchOfOrobas>
{
    protected override async Task OnUpgraded(TouchOfOrobas relic, int newLevel)
    {
        if (relic.UpgradedRelic is not { } id || relic.Owner.Relics.FirstOrDefault(r => r.Id == id) is not { } given)
            return;
        if (!RelicUpgrades.Upgrade(given))
            return;
        relic.Flash();
        await RelicUpgrades.RunUpgradeEffects(given);
    }
}

public class RunicPyramidUpgrade : NoRelicUpgrade<RunicPyramid>;
public class PaelsEyeUpgrade : NoRelicUpgrade<PaelsEye>;

/// <summary> Sleeps for 1 turn instead of 2. </summary>
public class PaelsLegionUpgrade : VarChangeUpgrade<PaelsLegion>
{
    protected override (string Key, int Change)[] Changes => [("Turns", -1)];
}

/// <summary>
/// Ignore paths 4 times instead of 3. The 3 is fixed in code and its "Rooms" var holds the uses left, so the
/// total lives in an added "Uses" var that the patch reads, and each upgrade raises both.
/// </summary>
public class WingedBootsUpgrade : CustomRelicUpgrade<WingedBoots>
{
    public const string UsesKey = "Uses";
    private const int BaseUses = 3;

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(UsesKey, BaseUses)];

    /// <summary>
    /// Raising "Rooms" too keeps the text right whichever comes first on load: the saved TimesUsed (which rewrites
    /// Rooms from Uses) or this upgrade.
    /// </summary>
    protected override void Apply(WingedBoots relic, int newLevel)
    {
        relic.DynamicVars[UsesKey].UpgradeValueBy(1);
        relic.DynamicVars["Rooms"].UpgradeValueBy(1);
    }

    /// <summary> Spent boots get their new use back. </summary>
    protected override Task OnUpgraded(WingedBoots relic, int newLevel)
    {
        if (!relic.IsUsedUp && relic.Status == RelicStatus.Disabled)
            relic.Status = RelicStatus.Normal;
        return Task.CompletedTask;
    }

    public static int Uses(WingedBoots relic) => IntValue(relic, UsesKey, BaseUses);

    [HarmonyPatch]
    private static class UsesPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.PropertyGetter(typeof(WingedBoots), nameof(WingedBoots.IsUsedUp)),
            AccessTools.PropertyGetter(typeof(WingedBoots), nameof(WingedBoots.DisplayAmount)),
            AccessTools.PropertySetter(typeof(WingedBoots), nameof(WingedBoots.TimesUsed)),
        ];

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
            UpgradePatching.ReplaceConstants(instructions, __originalMethod,
                (BaseUses, AccessTools.Method(typeof(WingedBootsUpgrade), nameof(Uses))));
    }
}

// ---- Other ----

/// <summary> Can't lose more than 15 HP in a turn instead of 20 (text overridden to read the var). </summary>
public class BeatingRemnantUpgrade : VarChangeUpgrade<BeatingRemnant>
{
    protected override (string Key, int Change)[] Changes => [("MaxHpLoss", -5)];
}

/// <summary> Heals to 75% instead of 50%. </summary>
public class LizardTailUpgrade : VarChangeUpgrade<LizardTail>
{
    protected override (string Key, int Change)[] Changes => [(HealVar.defaultName, 25)];
}

/// <summary> One upgrade: Upgrades your Byrd Swoop. </summary>
public class ByrdpipUpgrade : CustomRelicUpgrade<Byrdpip>
{
    protected override Task OnUpgraded(Byrdpip relic, int newLevel)
    {
        var owner = relic.Owner;
        IEnumerable<CardModel> cards = PileType.Deck.GetPile(owner).Cards;
        if (CombatManager.Instance.IsInProgress)
            cards = cards.Concat(owner.PlayerCombatState.AllCards);
        var swoops = cards.Where(c => c is ByrdSwoop && c.IsUpgradable).ToList();
        if (swoops.Count > 0)
        {
            relic.Flash();
            CardCmd.Upgrade(swoops, CardPreviewStyle.HorizontalLayout);
        }
        return Task.CompletedTask;
    }
}

/// <summary> Lose 3 HP at the start of each combat instead of 4. </summary>
public class RoyalPoisonUpgrade : VarChangeUpgrade<RoyalPoison>
{
    protected override (string Key, int Change)[] Changes => [(DamageVar.defaultName, -1)];
}

public class TeaOfDiscourtesyUpgrade : NoRelicUpgrade<TeaOfDiscourtesy>;

/// <summary> One upgrade: Wuppy gains 10 Max HP and heals 10. Its HP is saved state, so this happens once. </summary>
public class WuppyUpgrade : CustomRelicUpgrade<Wuppy>
{
    private const int ExtraHp = 10;

    protected override Task OnUpgraded(Wuppy relic, int newLevel)
    {
        if (relic.MaxHp == 0)
            return Task.CompletedTask; // Not set up yet: nothing to add to.
        relic.MaxHp += ExtraHp;
        relic.CurrentHp = Math.Min(relic.CurrentHp + ExtraHp, relic.MaxHp);
        if (relic.CombatWuppy is { } wuppy)
        {
            wuppy.SetMaxHpInternal(relic.MaxHp);
            wuppy.SetCurrentHpInternal(relic.CurrentHp);
        }
        relic.Flash();
        return Task.CompletedTask;
    }
}
