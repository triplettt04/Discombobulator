using Discombobulator.DiscombobulatorCode.Relics.Rare;
using Discombobulator.DiscombobulatorCode.Relics.Shop;
using Discombobulator.DiscombobulatorCode.Relics.Uncommon;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Events;

/// <summary>
/// Which relics the Relic Shrine can hand out for each boon. DRAFT: these lists still need sign-off.
/// <para>
/// Offense/Defense/Resources only filter the normal relic pool (Common/Uncommon/Rare/Shop), so a relic listed here
/// still respects character pools and is still removed from the pool once seen. Relics in no list only show up
/// from the Small offering (a fully random relic). Energy is a hand-picked list of Ancient relics instead, since
/// those never appear in the normal pool.
/// </para>
/// </summary>
public static class RelicShrinePools
{
    /// <summary> Damage, debuffs on enemies, and buffs that make attacks hit harder (Strength, Vigor...). </summary>
    public static readonly HashSet<ModelId> Offense = Ids(
        // Common
        typeof(BagOfMarbles), typeof(BronzeScales), typeof(FencingManual), typeof(FestivePopper), typeof(RedSkull),
        typeof(SneckoSkull), typeof(StrikeDummy), typeof(Vajra), typeof(Whetstone),
        // Uncommon
        typeof(Akabeko), typeof(Kusarigama), typeof(LetterOpener), typeof(MercuryHourglass), typeof(MiniatureCannon),
        typeof(PaperPhrog), typeof(ParryingShield), typeof(PenNib), typeof(PetrifiedToad), typeof(ReptileTrinket), typeof(SparklingRouge),
        typeof(SymbioticVirus), typeof(Tingsha), typeof(TwistedFunnel), typeof(WhittlingKnife),
        // Rare
        typeof(CharonsAshes), typeof(Fertilizer), typeof(Girya), typeof(Metronome), typeof(MiniRegent),
        typeof(MoltenEgg), typeof(RainbowRing), typeof(RuinedHelmet), typeof(Shuriken), typeof(StoneCalendar),
        typeof(UnsettlingLamp), typeof(MyceliumNetwork),
        // Shop
        typeof(Brimstone), typeof(GnarledHammer), typeof(MysticLighter), typeof(NinjaScroll), typeof(PunchDagger),
        typeof(ScreamingFlagon), typeof(SlingOfCourage), typeof(VitruvianMinion)
    );

    /// <summary> Block, buffs to self/allies (Dexterity, Focus, Plating...), healing, and Max HP. </summary>
    public static readonly HashSet<ModelId> Defense = Ids(
        // Common
        typeof(Anchor), typeof(BloodVial), typeof(BoneFlute), typeof(BookOfFiveRings), typeof(RedMask),
        typeof(DataDisk), typeof(ExerciseMat), typeof(Gorget), typeof(MealTicket), typeof(OddlySmoothStone),
        typeof(RegalPillow), typeof(Strawberry),
        // Uncommon
        typeof(BookRepairKnife), typeof(EternalFeather), typeof(GalacticDust), typeof(HornCleat),
        typeof(Orichalcum), typeof(OrnamentalFan), typeof(Pantograph), typeof(Pear), typeof(Permafrost),
        typeof(Planisphere), typeof(Regalite), typeof(RippleBasin), typeof(SelfFormingClay), typeof(SparklingRouge),
        typeof(TuningFork), typeof(Vambrace),
        // Rare
        typeof(BeatingRemnant), typeof(LizardTail), typeof(CaptainsWheel), typeof(CloakClasp), typeof(ConductorsBaton), typeof(DemonTongue),
        typeof(HelicalDart), typeof(IntimidatingHelmet), typeof(Kunai), typeof(Mango), typeof(MeatOnTheBone),
        typeof(PaperKrane), typeof(SturdyClamp), typeof(ToughBandages), typeof(ToxicEgg), typeof(TungstenRod),
        typeof(Twine),
        // Shop
        typeof(BeltBuckle), typeof(DragonFruit), typeof(LeesWaffle), typeof(TheAbacus), typeof(UndyingSigil)
    );

    /// <summary> Card draw, card generation, and other in-combat resources (small energy, orb slots, stars). </summary>
    public static readonly HashSet<ModelId> Resources = Ids(
        // Common
        typeof(BagOfPreparation), typeof(CentennialPuzzle), typeof(HappyFlower), typeof(Lantern),
        typeof(Pendulum), typeof(VenerableTeaSet),
        // Uncommon
        typeof(Candelabra), typeof(FuneraryMask), typeof(GoldPlatedCables), typeof(GremlinHorn), typeof(JossPaper),
        typeof(Nunchaku), typeof(Ocarina), typeof(StoneCracker), typeof(ExpansionModule),
        // Rare
        typeof(ArtOfWar), typeof(Bellows), typeof(BigHat), typeof(Bookmark), typeof(Chandelier),
        typeof(EmotionChip), typeof(GamblingChip), typeof(GamePiece), typeof(IceCream), typeof(IvoryTile),
        typeof(LunarPastry), typeof(MummifiedHand), typeof(OrangeDough), typeof(Pocketwatch), typeof(PowerCell),
        typeof(RazorTooth), typeof(Shovel), typeof(UnceasingTop), typeof(VexingPuzzlebox), typeof(Counterweight),
        typeof(FluctuatingModule),
        // Shop
        typeof(BizarreLamp), typeof(Bread), typeof(BurningSticks), typeof(DollysMirror), typeof(MiniatureTent),
        typeof(RunicCapacitor), typeof(Toolbox), typeof(WingCharm), typeof(Flywheel)
    );

    /// <summary> Large offering, "energy": Ancient relics that give energy (most with a drawback). </summary>
    public static readonly HashSet<ModelId> Energy = Ids(
        typeof(BlessedAntler), typeof(BloodSoakedRose), typeof(Ectoplasm), typeof(PaelsFlesh),
        typeof(PhilosophersStone), typeof(PrismaticGem), typeof(PumpkinCandle), typeof(Sozu),
        typeof(SpikedGauntlets), typeof(VelvetChoker), typeof(SealOfGold), typeof(BoomingConch),
        typeof(VeryHotCocoa)
    );

    private static HashSet<ModelId> Ids(params Type[] relicTypes) =>
        relicTypes.Select(ModelDb.GetId).ToHashSet();
}
