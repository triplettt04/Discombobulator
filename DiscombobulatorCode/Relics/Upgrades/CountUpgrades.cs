using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// Changes existing vars by a fixed amount per level, for relics where the automatic upgrade (+1 to every var) goes
/// the wrong way, e.g. "every 3 Attacks" should become "every 2". Only the vars listed change.
/// </summary>
public abstract class VarChangeUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    protected abstract (string Key, int Change)[] Changes { get; }

    protected override void Apply(TRelic relic, int newLevel)
    {
        foreach (var (key, change) in Changes)
            relic.DynamicVars[key].UpgradeValueBy(change);
    }
}

/// <summary> A <see cref="VarChangeUpgrade{TRelic}"/> that lowers the relic's Cards count by 1. </summary>
public abstract class FewerCardsUpgrade<TRelic> : VarChangeUpgrade<TRelic> where TRelic : RelicModel
{
    protected virtual int Change => -1;

    protected override (string Key, int Change)[] Changes => [(CardsVar.defaultName, Change)];
}

// Every 3 Attacks/Skills in a single turn → every 2.
public class KunaiUpgrade : FewerCardsUpgrade<Kunai>;
public class ShurikenUpgrade : FewerCardsUpgrade<Shuriken>;
public class OrnamentalFanUpgrade : FewerCardsUpgrade<OrnamentalFan>;
public class LetterOpenerUpgrade : FewerCardsUpgrade<LetterOpener>;
public class KusarigamaUpgrade : FewerCardsUpgrade<Kusarigama>;

// Every 10 Attacks/Skills → every 8.
public class NunchakuUpgrade : FewerCardsUpgrade<Nunchaku>
{
    protected override int Change => -2;
}

public class TuningForkUpgrade : FewerCardsUpgrade<TuningFork>
{
    protected override int Change => -2;
}

/// <summary> Every 4 cards played → every 3. </summary>
public class IronClubUpgrade : FewerCardsUpgrade<IronClub>;

/// <summary> Every 5 cards added to your Deck → every 4. </summary>
public class BookOfFiveRingsUpgrade : FewerCardsUpgrade<BookOfFiveRings>;

/// <summary> Heal per 5 cards in your Deck → per 4. </summary>
public class EternalFeatherUpgrade : FewerCardsUpgrade<EternalFeather>;

/// <summary> Draw 2 fewer cards → 1 fewer. </summary>
public class BigMushroomUpgrade : FewerCardsUpgrade<BigMushroom>;

/// <summary> Shuffle 3 Dazed → 2. </summary>
public class BlessedAntlerUpgrade : FewerCardsUpgrade<BlessedAntler>;

/// <summary> The 6th card each turn is free → the 5th (text overridden to read the var). </summary>
public class BrilliantScarfUpgrade : FewerCardsUpgrade<BrilliantScarf>;

// ---- Relics whose count, cost or wait goes down when upgraded (the automatic +1 would raise it). ----

/// <summary> Every 3 normal combats → every 2. </summary>
public class FishingRodUpgrade : VarChangeUpgrade<FishingRod>
{
    protected override (string Key, int Change)[] Changes => [("Combats", -1)];
}

/// <summary> A Relic every 2 sacrifices → every sacrifice. </summary>
public class PaelsWingUpgrade : VarChangeUpgrade<PaelsWing>
{
    protected override (string Key, int Change)[] Changes => [("Sacrifices", -1)];
}

/// <summary> Transforms after 5 Elites → after 4. </summary>
public class SwordOfStoneUpgrade : VarChangeUpgrade<SwordOfStone>
{
    protected override (string Key, int Change)[] Changes => [("Elites", -1)];
}

/// <summary> +3 damage, and 7 Orbs → 6. </summary>
public class MetronomeUpgrade : VarChangeUpgrade<Metronome>
{
    protected override (string Key, int Change)[] Changes => [(DamageVar.defaultName, 3), ("OrbCount", -1)];
}

/// <summary> +3 damage, and at the end of turn 7 → turn 6. </summary>
public class StoneCalendarUpgrade : VarChangeUpgrade<StoneCalendar>
{
    protected override (string Key, int Change)[] Changes => [(DamageVar.defaultName, 3), ("DamageTurn", -1)];
}

/// <summary> +1 Energy, and spend 3 Gold → 2. </summary>
public class SealOfGoldUpgrade : VarChangeUpgrade<SealOfGold>
{
    protected override (string Key, int Change)[] Changes => [(EnergyVar.defaultName, 1), (GoldVar.defaultName, -1)];
}

/// <summary> +2 Block; still triggers on cards costing 2 or more. </summary>
public class IntimidatingHelmetUpgrade : VarChangeUpgrade<IntimidatingHelmet>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 2)];
}

/// <summary> +3 damage; still needs 10 Block. </summary>
public class ParryingShieldUpgrade : VarChangeUpgrade<ParryingShield>
{
    protected override (string Key, int Change)[] Changes => [(DamageVar.defaultName, 3)];
}

/// <summary> Every 10 Stars spent → every 8. </summary>
public class GalacticDustUpgrade : VarChangeUpgrade<GalacticDust>
{
    protected override (string Key, int Change)[] Changes => [(StarsVar.defaultName, -2)];
}

/// <summary> +1 card, and every 3 turns → every 2. </summary>
public class PendulumUpgrade : VarChangeUpgrade<Pendulum>
{
    protected override (string Key, int Change)[] Changes => [(CardsVar.defaultName, 1), ("Turns", -1)];
}

/// <summary> +1 card, and every 4 turns → every 3. </summary>
public class PollinousCoreUpgrade : VarChangeUpgrade<PollinousCore>
{
    protected override (string Key, int Change)[] Changes => [(CardsVar.defaultName, 1), ("Turns", -1)];
}

/// <summary> +1 Energy, and every 5 turns → every 4. </summary>
public class FakeHappyFlowerUpgrade : VarChangeUpgrade<FakeHappyFlower>
{
    protected override (string Key, int Change)[] Changes => [(EnergyVar.defaultName, 1), ("Turns", -1)];
}

/// <summary> 4 Relics instead of 3. Its "5 combats" is fixed in code (and overwrites the var), so that stays. </summary>
public class WongosMysteryTicketUpgrade : VarChangeUpgrade<WongosMysteryTicket>
{
    protected override (string Key, int Change)[] Changes => [(RepeatVar.defaultName, 1)];
}

/// <summary> A Wax Relic melts every 4 combats instead of 3. No extra Wax Relics. </summary>
public class ToyBoxUpgrade : VarChangeUpgrade<ToyBox>
{
    protected override (string Key, int Change)[] Changes => [("Combats", 1)];
}

// ---- Hand-tuned amounts where the automatic upgrade is too small for the relic's size. ----

/// <summary> Prices reduced by 30% instead of 20% (the automatic Discount upgrade is +25). </summary>
public class TheCourierUpgrade : VarChangeUpgrade<TheCourier>
{
    protected override (string Key, int Change)[] Changes => [("Discount", 10)];
}

public class MealTicketUpgrade : VarChangeUpgrade<MealTicket>
{
    protected override (string Key, int Change)[] Changes => [(HealVar.defaultName, 5)];
}

public class PantographUpgrade : VarChangeUpgrade<Pantograph>
{
    protected override (string Key, int Change)[] Changes => [(HealVar.defaultName, 5)];
}

public class RegalPillowUpgrade : VarChangeUpgrade<RegalPillow>
{
    protected override (string Key, int Change)[] Changes => [(HealVar.defaultName, 5)];
}

public class BathTowelUpgrade : VarChangeUpgrade<BathTowel>
{
    protected override (string Key, int Change)[] Changes => [(HealVar.defaultName, 2)];
}

/// <summary> Heal +3; the HP threshold keeps the automatic +25. </summary>
public class MeatOnTheBoneUpgrade : VarChangeUpgrade<MeatOnTheBone>
{
    protected override (string Key, int Change)[] Changes => [("HpThreshold", 25), (HealVar.defaultName, 3)];
}

public class DiamondDiademUpgrade : VarChangeUpgrade<DiamondDiadem>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 10)];
}

public class CaptainsWheelUpgrade : VarChangeUpgrade<CaptainsWheel>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 9)];
}

public class HornCleatUpgrade : VarChangeUpgrade<HornCleat>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 6)];
}

public class AnchorUpgrade : VarChangeUpgrade<Anchor>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 4)];
}

public class FakeAnchorUpgrade : VarChangeUpgrade<FakeAnchor>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 2)];
}

public class ScreamingFlagonUpgrade : VarChangeUpgrade<ScreamingFlagon>
{
    protected override (string Key, int Change)[] Changes => [(DamageVar.defaultName, 10)];
}

public class StoneHumidifierUpgrade : VarChangeUpgrade<StoneHumidifier>
{
    protected override (string Key, int Change)[] Changes => [(MaxHpVar.defaultName, 2)];
}

public class DarkstonePeriaptUpgrade : VarChangeUpgrade<DarkstonePeriapt>
{
    protected override (string Key, int Change)[] Changes => [(MaxHpVar.defaultName, 2)];
}

public class ExerciseMatUpgrade : VarChangeUpgrade<ExerciseMat>
{
    protected override (string Key, int Change)[] Changes => [("StretchPower", 3)];
}

public class WhittlingKnifeUpgrade : VarChangeUpgrade<WhittlingKnife>
{
    protected override (string Key, int Change)[] Changes => [("AimPower", 2)];
}

// ---- Relics that start at 1, where the automatic +2/+3 would triple or quadruple them: +1 instead. ----

public class DaughterOfTheWindUpgrade : VarChangeUpgrade<DaughterOfTheWind>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 1)];
}

public class CloakClaspUpgrade : VarChangeUpgrade<CloakClasp>
{
    protected override (string Key, int Change)[] Changes => [(BlockVar.defaultName, 1)];
}

public class ForgottenSoulUpgrade : VarChangeUpgrade<ForgottenSoul>
{
    protected override (string Key, int Change)[] Changes => [(DamageVar.defaultName, 1)];
}

public class ObsidianViceUpgrade : VarChangeUpgrade<ObsidianVice>
{
    protected override (string Key, int Change)[] Changes => [(DamageVar.defaultName, 1)];
}

public class FakeStrikeDummyUpgrade : VarChangeUpgrade<FakeStrikeDummy>
{
    protected override (string Key, int Change)[] Changes => [("ExtraDamage", 1)];
}

public class SneckoSkullUpgrade : VarChangeUpgrade<SneckoSkull>
{
    protected override (string Key, int Change)[] Changes => [("PoisonPower", 1)];
}
