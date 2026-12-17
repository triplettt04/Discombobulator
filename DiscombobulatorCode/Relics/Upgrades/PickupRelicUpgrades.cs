using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Upon-pickup relics: every upgrade (any number of them) performs the pickup effect again. </summary>
public abstract class RepeatPickupUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    public override int MaxLevel => int.MaxValue;

    protected override async Task OnUpgraded(TRelic relic, int newLevel)
    {
        relic.Flash();
        await Repeat(relic);
    }

    /// <summary> The pickup effect; the relic's own by default. </summary>
    protected virtual Task Repeat(TRelic relic) => relic.AfterObtained();

    /// <summary> The relic's own "upgradeEffect" text if it has one. </summary>
    protected override LocString? UpgradeEffectText(TRelic relic) =>
        base.UpgradeEffectText(relic)
        ?? new LocString("static_hover_tips", "DISCOMBOBULATOR-UPGRADE_EFFECT.repeatPickup");
}

public class DowsingRodUpgrade : RepeatPickupUpgrade<DowsingRod>;
public class ElectricShrympUpgrade : RepeatPickupUpgrade<ElectricShrymp>;
public class GlassEyeUpgrade : RepeatPickupUpgrade<GlassEye>;
public class JewelryBoxUpgrade : RepeatPickupUpgrade<JewelryBox>;
public class LeadPaperweightUpgrade : RepeatPickupUpgrade<LeadPaperweight>;
public class LostCofferUpgrade : RepeatPickupUpgrade<LostCoffer>;
public class MassiveScrollUpgrade : RepeatPickupUpgrade<MassiveScroll>;
public class NeowsSacrificeUpgrade : RepeatPickupUpgrade<NeowsSacrifice>;
public class NeowsTormentUpgrade : RepeatPickupUpgrade<NeowsTorment>;
public class NutritiousSoupUpgrade : RepeatPickupUpgrade<NutritiousSoup>;
public class PaelsHornUpgrade : RepeatPickupUpgrade<PaelsHorn>;
public class PandorasBoxUpgrade : RepeatPickupUpgrade<PandorasBox>;
public class ScrollBoxesUpgrade : RepeatPickupUpgrade<ScrollBoxes>;
public class SmallCapsuleUpgrade : RepeatPickupUpgrade<SmallCapsule>;
public class StorybookUpgrade : RepeatPickupUpgrade<Storybook>;
public class TanxsWhistleUpgrade : RepeatPickupUpgrade<TanxsWhistle>;
public class DollysMirrorUpgrade : RepeatPickupUpgrade<DollysMirror>;

// Pickup relics with a number: they repeat at their normal number (Sand Castle+ upgrades another 6 cards).
public class ArcaneScrollUpgrade : RepeatPickupUpgrade<ArcaneScroll>;
public class AstrolabeUpgrade : RepeatPickupUpgrade<Astrolabe>;
public class BeautifulBraceletUpgrade : RepeatPickupUpgrade<BeautifulBracelet>;
public class BiiigHugUpgrade : RepeatPickupUpgrade<BiiigHug>;
public class CallingBellUpgrade : RepeatPickupUpgrade<CallingBell>;
public class ClawsUpgrade : RepeatPickupUpgrade<Claws>;
public class EmptyCageUpgrade : RepeatPickupUpgrade<EmptyCage>;
public class FakeLeesWaffleUpgrade : RepeatPickupUpgrade<FakeLeesWaffle>;
public class FakeMangoUpgrade : RepeatPickupUpgrade<FakeMango>;
public class GnarledHammerUpgrade : RepeatPickupUpgrade<GnarledHammer>;
public class GoldenPearlUpgrade : RepeatPickupUpgrade<GoldenPearl>;
public class KaleidoscopeUpgrade : RepeatPickupUpgrade<Kaleidoscope>;
public class KifudaUpgrade : RepeatPickupUpgrade<Kifuda>;
public class LargeCapsuleUpgrade : RepeatPickupUpgrade<LargeCapsule>;
public class LeafyPoulticeUpgrade : RepeatPickupUpgrade<LeafyPoultice>;
public class LeesWaffleUpgrade : RepeatPickupUpgrade<LeesWaffle>;
public class LoomingFruitUpgrade : RepeatPickupUpgrade<LoomingFruit>;
public class MangoUpgrade : RepeatPickupUpgrade<Mango>;
public class NewLeafUpgrade : RepeatPickupUpgrade<NewLeaf>;
public class NutritiousOysterUpgrade : RepeatPickupUpgrade<NutritiousOyster>;
public class OldCoinUpgrade : RepeatPickupUpgrade<OldCoin>;
public class OrreryUpgrade : RepeatPickupUpgrade<Orrery>;
public class PearUpgrade : RepeatPickupUpgrade<Pear>;
public class PomanderUpgrade : RepeatPickupUpgrade<Pomander>;
public class PreciseScissorsUpgrade : RepeatPickupUpgrade<PreciseScissors>;
public class PunchDaggerUpgrade : RepeatPickupUpgrade<PunchDagger>;
public class RoyalStampUpgrade : RepeatPickupUpgrade<RoyalStamp>;
public class SandCastleUpgrade : RepeatPickupUpgrade<SandCastle>;
public class SeaGlassUpgrade : RepeatPickupUpgrade<SeaGlass>;
public class SignetRingUpgrade : RepeatPickupUpgrade<SignetRing>;
public class StrawberryUpgrade : RepeatPickupUpgrade<Strawberry>;
public class TriBoomerangUpgrade : RepeatPickupUpgrade<TriBoomerang>;
public class WarPaintUpgrade : RepeatPickupUpgrade<WarPaint>;
public class WhetstoneUpgrade : RepeatPickupUpgrade<Whetstone>;
public class YummyCookieUpgrade : RepeatPickupUpgrade<YummyCookie>;

/// <summary> A pickup relic that repeats its pickup only once (one upgrade). </summary>
public abstract class OncePickupUpgrade<TRelic> : RepeatPickupUpgrade<TRelic> where TRelic : RelicModel
{
    public override int MaxLevel => 1;
}

// Potion slots.
public class AlchemicalCofferUpgrade : OncePickupUpgrade<AlchemicalCoffer>;
public class PhialHolsterUpgrade : OncePickupUpgrade<PhialHolster>;
public class PotionBeltUpgrade : OncePickupUpgrade<PotionBelt>;

// Pickups with a downside, repeated downside included.
public class CursedPearlUpgrade : OncePickupUpgrade<CursedPearl>;
public class DistinguishedCapeUpgrade : OncePickupUpgrade<DistinguishedCape>;
public class NeowsBonesUpgrade : OncePickupUpgrade<NeowsBones>;
public class HeftyTabletUpgrade : OncePickupUpgrade<HeftyTablet>;
public class PreservedFogUpgrade : OncePickupUpgrade<PreservedFog>;
public class FragrantMushroomUpgrade : OncePickupUpgrade<FragrantMushroom>;
public class PrecariousShearsUpgrade : OncePickupUpgrade<PrecariousShears>;
public class SereTalonUpgrade : OncePickupUpgrade<SereTalon>;

/// <summary>
/// A relic whose relic form can't be upgraded (its slotted form still can). Stops the automatic upgrade from changing
/// its numbers.
/// </summary>
public abstract class NoRelicUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    public override int MaxLevel => 0;
}

/// <summary> Removes cards and gives them back over time; repeating that needs its own design. </summary>
public class PaelsToothUpgrade : NoRelicUpgrade<PaelsTooth>;

/// <summary>
/// Upgrades your last Basic Strike and Defend again. The base effect picks the last ones even if they're already
/// Upgraded, which would do nothing the second time, so this picks the last ones that can still be Upgraded.
/// </summary>
public class NeowsTalismanUpgrade : RepeatPickupUpgrade<NeowsTalisman>
{
    protected override Task Repeat(NeowsTalisman relic)
    {
        var basics = PileType.Deck.GetPile(relic.Owner).Cards.Where(c => c.Rarity == CardRarity.Basic && c.IsUpgradable).ToList();
        foreach (var tag in new[] { CardTag.Strike, CardTag.Defend })
        {
            if (basics.LastOrDefault(c => c.Tags.Contains(tag)) is { } card)
                CardCmd.Upgrade(card);
        }
        return Task.CompletedTask;
    }
}

/// <summary> Loses all Gold again, and the next card reward is Enchanted with Glam again. </summary>
public class SilkenTressUpgrade : RepeatPickupUpgrade<SilkenTress>
{
    private static readonly Lazy<Action<SilkenTress, bool>?> SetIsUsed = UpgradePatching.Bind("SilkenTress.IsUsed setter",
        () => AccessTools.MethodDelegate<Action<SilkenTress, bool>>(AccessTools.PropertySetter(typeof(SilkenTress), "IsUsed")));

    protected override async Task Repeat(SilkenTress relic)
    {
        SetIsUsed.Value?.Invoke(relic, false);
        relic.Status = RelicStatus.Normal;
        await relic.AfterObtained();
    }

    /// <summary> No longer reads as used up. </summary>
    protected override void ApplyEffectToPreview(SilkenTress copy) => SetIsUsed.Value?.Invoke(copy, false);
}

/// <summary>
/// The pickup effect replaces the current Act's Map; repeating it mid-Act would rebuild the Map under you, so the
/// upgrade gives the NEXT Act the special path as well (nothing past the final Act).
/// </summary>
public class GoldenCompassUpgrade : RepeatPickupUpgrade<GoldenCompass>
{
    private static int ExtraAct(GoldenCompass relic) => SlottedRelicsSpire.ExtraGoldenPathAct[relic];

    protected override Task Repeat(GoldenCompass relic)
    {
        SlottedRelicsSpire.ExtraGoldenPathAct[relic] = relic.Owner.RunState.CurrentActIndex + 1;
        return Task.CompletedTask;
    }

    /// <summary> Nothing in the final Act. </summary>
    protected override LocString? UpgradeEffectText(GoldenCompass relic) =>
        relic.Owner.RunState.CurrentActIndex + 1 >= relic.Owner.RunState.Acts.Count
            ? null
            : base.UpgradeEffectText(relic);

    [HarmonyPatch(typeof(GoldenCompass), nameof(GoldenCompass.ModifyGeneratedMap))]
    internal static class MapPatch
    {
        private static void Postfix(GoldenCompass __instance, IRunState runState, int actIndex, ref ActMap __result)
        {
            if (actIndex >= 0 && actIndex == ExtraAct(__instance) && actIndex != __instance.GoldenPathAct)
                __result = new GoldenPathActMap(runState);
        }
    }

    [HarmonyPatch(typeof(GoldenCompass), nameof(GoldenCompass.ModifyUnknownMapPointRoomTypes))]
    internal static class UnknownRoomsPatch
    {
        private static void Postfix(GoldenCompass __instance, ref IReadOnlySet<RoomType> __result)
        {
            if (__instance.Owner.RunState.CurrentActIndex == ExtraAct(__instance))
                __result = new HashSet<RoomType> { RoomType.Event };
        }
    }
}

// Repeat their pickup, any number of times.
public class CauldronUpgrade : RepeatPickupUpgrade<Cauldron>;
public class PaelsGrowthUpgrade : RepeatPickupUpgrade<PaelsGrowth>;

/// <summary>
/// Upgrades one of your character's Ancient cards in your Deck, if any can be, instead of giving its card again.
/// </summary>
public class DustyTomeUpgrade : RepeatPickupUpgrade<DustyTome>
{
    private static CardModel? UpgradableAncientCard(Player player)
    {
        var pool = player.Character.CardPool.AllCardIds;
        return PileType.Deck.GetPile(player).Cards
            .FirstOrDefault(c => c.Rarity == CardRarity.Ancient && c.IsUpgradable && pool.Contains(c.Id));
    }

    protected override Task Repeat(DustyTome relic)
    {
        if (UpgradableAncientCard(relic.Owner) is { } card)
            CardCmd.Upgrade([card], CardPreviewStyle.HorizontalLayout);
        return Task.CompletedTask;
    }

    protected override LocString? UpgradeEffectText(DustyTome relic)
    {
        if (UpgradableAncientCard(relic.Owner) is not { } card)
            return null;
        var text = base.UpgradeEffectText(relic);
        text?.Add("Card", card.Title);
        return text;
    }
}

// Not upgradable in relic form.
public class CircletUpgrade : NoRelicUpgrade<Circlet>;
public class FakeMerchantsRugUpgrade : NoRelicUpgrade<FakeMerchantsRug>;
public class FakeSneckoEyeUpgrade : NoRelicUpgrade<FakeSneckoEye>;
public class IceCreamUpgrade : NoRelicUpgrade<IceCream>;
public class JuzuBraceletUpgrade : NoRelicUpgrade<JuzuBracelet>;
public class MeatCleaverUpgrade : NoRelicUpgrade<MeatCleaver>;
public class MiniatureTentUpgrade : NoRelicUpgrade<MiniatureTent>;
public class WongoCustomerAppreciationBadgeUpgrade : NoRelicUpgrade<WongoCustomerAppreciationBadge>;
