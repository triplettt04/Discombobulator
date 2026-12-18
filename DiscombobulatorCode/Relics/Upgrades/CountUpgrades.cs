using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// Changes existing vars by a fixed amount per level, for relics where the automatic upgrade goes the wrong way or is
/// the wrong size. Only the vars listed change.
/// </summary>
public abstract class VarChangeUpgrade<TRelic>(params (string Key, int Change)[] changes) : CustomRelicUpgrade<TRelic>
    where TRelic : RelicModel
{
    public override IEnumerable<string> RequiredVars => changes.Select(c => c.Key);

    // A var the game no longer has is skipped; RelicUpgradeRegistry logs it at startup.
    protected override void Apply(TRelic relic, int newLevel)
    {
        foreach (var (key, change) in changes)
            if (relic.DynamicVars.TryGetValue(key, out var dynamicVar))
                dynamicVar.UpgradeValueBy(change);
    }
}

/// <summary>
/// For a relic whose number is hardcoded: adds a var at the base-game value (<paramref name="baseValue"/>) and changes
/// it by <paramref name="change"/> per level. A patch in the subclass makes the relic read it. Pass
/// <paramref name="create"/> for a var type other than a plain DynamicVar (e.g. a CardsVar).
/// </summary>
public abstract class ExtraVarUpgrade<TRelic>(string key, decimal baseValue, decimal change,
    Func<string, decimal, DynamicVar>? create = null) : CustomRelicUpgrade<TRelic>
    where TRelic : RelicModel
{
    public override IEnumerable<DynamicVar> ExtraVars =>
        [create?.Invoke(key, baseValue) ?? new DynamicVar(key, baseValue)];

    protected override void Apply(TRelic relic, int newLevel) => relic.DynamicVars[key].UpgradeValueBy(change);

    /// <summary> For <paramref name="create"/>: a CardsVar named <paramref name="name"/>. </summary>
    protected static DynamicVar Cards(string name, decimal value) => new CardsVar(name, (int)value);
}

// Every 3 Attacks/Skills in a single turn → every 2.
public class KunaiUpgrade() : VarChangeUpgrade<Kunai>((CardsVar.defaultName, -1));
public class ShurikenUpgrade() : VarChangeUpgrade<Shuriken>((CardsVar.defaultName, -1));
public class OrnamentalFanUpgrade() : VarChangeUpgrade<OrnamentalFan>((CardsVar.defaultName, -1));
public class LetterOpenerUpgrade() : VarChangeUpgrade<LetterOpener>((CardsVar.defaultName, -1));
public class KusarigamaUpgrade() : VarChangeUpgrade<Kusarigama>((CardsVar.defaultName, -1));

// Every 10 Attacks/Skills → every 8.
public class NunchakuUpgrade() : VarChangeUpgrade<Nunchaku>((CardsVar.defaultName, -2));
public class TuningForkUpgrade() : VarChangeUpgrade<TuningFork>((CardsVar.defaultName, -2));

/// <summary> Every 4 cards played → every 3. </summary>
public class IronClubUpgrade() : VarChangeUpgrade<IronClub>((CardsVar.defaultName, -1));

/// <summary> Every 5 cards added to your Deck → every 4. </summary>
public class BookOfFiveRingsUpgrade() : VarChangeUpgrade<BookOfFiveRings>((CardsVar.defaultName, -1));

/// <summary> Heal per 5 cards in your Deck → per 4. </summary>
public class EternalFeatherUpgrade() : VarChangeUpgrade<EternalFeather>((CardsVar.defaultName, -1));

/// <summary> Draw 2 fewer cards → 1 fewer. </summary>
public class BigMushroomUpgrade() : VarChangeUpgrade<BigMushroom>((CardsVar.defaultName, -1));

/// <summary> Shuffle 3 Dazed → 1. </summary>
public class BlessedAntlerUpgrade() : VarChangeUpgrade<BlessedAntler>((CardsVar.defaultName, -2));

/// <summary> The 6th card each turn is free → the 5th (text overridden to read the var). </summary>
public class BrilliantScarfUpgrade() : VarChangeUpgrade<BrilliantScarf>((CardsVar.defaultName, -1));

/// <summary> Play up to 9 cards per turn instead of 6. Its Energy stays the same. </summary>
public class VelvetChokerUpgrade() : VarChangeUpgrade<VelvetChoker>((CardsVar.defaultName, 3));

/// <summary> Applies 1 fewer Mushroom. </summary>
public class FairySporesUpgrade() : VarChangeUpgrade<FairySpores>((MushroomPower.Name, -1));

// ---- Relics whose count, cost or wait goes down when upgraded (the automatic +1 would raise it). ----

/// <summary> Every 3 normal combats → every 2. </summary>
public class FishingRodUpgrade() : VarChangeUpgrade<FishingRod>(("Combats", -1));

/// <summary> A Relic every 2 sacrifices → every sacrifice. </summary>
public class PaelsWingUpgrade() : VarChangeUpgrade<PaelsWing>(("Sacrifices", -1));

/// <summary> Transforms after 5 Elites → after 4. </summary>
public class SwordOfStoneUpgrade() : VarChangeUpgrade<SwordOfStone>(("Elites", -1));

/// <summary> +3 damage, and 7 Orbs → 6. </summary>
public class MetronomeUpgrade() : VarChangeUpgrade<Metronome>((DamageVar.defaultName, 3), ("OrbCount", -1));

/// <summary> +3 damage, and at the end of turn 7 → turn 6. </summary>
public class StoneCalendarUpgrade() : VarChangeUpgrade<StoneCalendar>((DamageVar.defaultName, 3), ("DamageTurn", -1));

/// <summary> +1 Energy, and spend 3 Gold → 2. </summary>
public class SealOfGoldUpgrade() : VarChangeUpgrade<SealOfGold>((EnergyVar.defaultName, 1), (GoldVar.defaultName, -1));

/// <summary> +2 Block; still triggers on cards costing 2 or more. </summary>
public class IntimidatingHelmetUpgrade() : VarChangeUpgrade<IntimidatingHelmet>((BlockVar.defaultName, 2));

/// <summary> +3 damage; still needs 10 Block. </summary>
public class ParryingShieldUpgrade() : VarChangeUpgrade<ParryingShield>((DamageVar.defaultName, 3));

/// <summary> Every 10 Stars spent → every 8. </summary>
public class GalacticDustUpgrade() : VarChangeUpgrade<GalacticDust>((StarsVar.defaultName, -2));

/// <summary>
/// "Every N turns" relics: N goes down by 1 and the effect stays the same. The relic's turn counter is capped so a
/// counter already past the new N still triggers on the next turn instead of skipping a cycle.
/// </summary>
public abstract class TurnCountUpgrade<TRelic>(Func<TRelic, int> getTurnsSeen, Action<TRelic, int> setTurnsSeen)
    : CustomRelicUpgrade<TRelic>
    where TRelic : RelicModel
{
    private const string TurnsKey = "Turns";

    public override IEnumerable<string> RequiredVars => [TurnsKey];

    protected override void Apply(TRelic relic, int newLevel)
    {
        if (!relic.DynamicVars.TryGetValue(TurnsKey, out var turns))
            return;

        turns.UpgradeValueBy(-1);
        if (!relic.IsMutable)
            return;
        setTurnsSeen(relic, Math.Min(getTurnsSeen(relic), turns.IntValue - 1));
    }
}

/// <summary> Every 3 turns → every 2. </summary>
public class HappyFlowerUpgrade() : TurnCountUpgrade<HappyFlower>(r => r.TurnsSeen, (r, v) => r.TurnsSeen = v);

/// <summary> Every 5 turns → every 4. </summary>
public class FakeHappyFlowerUpgrade() : TurnCountUpgrade<FakeHappyFlower>(r => r.TurnsSeen, (r, v) => r.TurnsSeen = v);

/// <summary> Every 3 turns → every 2. </summary>
public class PendulumUpgrade() : TurnCountUpgrade<Pendulum>(r => r.TurnsSeen, (r, v) => r.TurnsSeen = v);

/// <summary> Every 4 turns → every 3. </summary>
public class PollinousCoreUpgrade() : TurnCountUpgrade<PollinousCore>(r => r.TurnsSeen, (r, v) => r.TurnsSeen = v);

/// <summary> 4 Relics instead of 3. Its "5 combats" is fixed in code (and overwrites the var), so that stays. </summary>
public class WongosMysteryTicketUpgrade() : VarChangeUpgrade<WongosMysteryTicket>((RepeatVar.defaultName, 1));

/// <summary> A Wax Relic melts every 4 combats instead of 3. No extra Wax Relics. </summary>
public class ToyBoxUpgrade() : VarChangeUpgrade<ToyBox>(("Combats", 1));

// ---- Hand-tuned amounts where the automatic upgrade is too small for the relic's size. ----

/// <summary> Prices reduced by 30% instead of 20% (the automatic Discount upgrade is +25). </summary>
public class TheCourierUpgrade() : VarChangeUpgrade<TheCourier>(("Discount", 10));

public class MealTicketUpgrade() : VarChangeUpgrade<MealTicket>((HealVar.defaultName, 5));

public class PantographUpgrade() : VarChangeUpgrade<Pantograph>((HealVar.defaultName, 5));

public class RegalPillowUpgrade() : VarChangeUpgrade<RegalPillow>((HealVar.defaultName, 5));

public class BathTowelUpgrade() : VarChangeUpgrade<BathTowel>((HealVar.defaultName, 2));

/// <summary> Heal +3; the HP threshold keeps the automatic +25. </summary>
public class MeatOnTheBoneUpgrade() : VarChangeUpgrade<MeatOnTheBone>(("HpThreshold", 25), (HealVar.defaultName, 3));

public class DiamondDiademUpgrade() : VarChangeUpgrade<DiamondDiadem>((BlockVar.defaultName, 10));

public class CaptainsWheelUpgrade() : VarChangeUpgrade<CaptainsWheel>((BlockVar.defaultName, 9));

public class HornCleatUpgrade() : VarChangeUpgrade<HornCleat>((BlockVar.defaultName, 6));

public class AnchorUpgrade() : VarChangeUpgrade<Anchor>((BlockVar.defaultName, 4));

public class FakeAnchorUpgrade() : VarChangeUpgrade<FakeAnchor>((BlockVar.defaultName, 2));

public class ScreamingFlagonUpgrade() : VarChangeUpgrade<ScreamingFlagon>((DamageVar.defaultName, 10));

public class StoneHumidifierUpgrade() : VarChangeUpgrade<StoneHumidifier>((MaxHpVar.defaultName, 2));

public class DarkstonePeriaptUpgrade() : VarChangeUpgrade<DarkstonePeriapt>((MaxHpVar.defaultName, 2));

public class ExerciseMatUpgrade() : VarChangeUpgrade<ExerciseMat>(("StretchPower", 3));

public class WhittlingKnifeUpgrade() : VarChangeUpgrade<WhittlingKnife>(("AimPower", 2));

public class ToxicBreathUpgrade() : VarChangeUpgrade<ToxicBreath>(("PoisonPower", 2));

// ---- Relics that start at 1, where the automatic +2/+3 would triple or quadruple them: +1 instead. ----

public class DaughterOfTheWindUpgrade() : VarChangeUpgrade<DaughterOfTheWind>((BlockVar.defaultName, 1));

public class CloakClaspUpgrade() : VarChangeUpgrade<CloakClasp>((BlockVar.defaultName, 1));

public class ForgottenSoulUpgrade() : VarChangeUpgrade<ForgottenSoul>((DamageVar.defaultName, 1));

public class ObsidianViceUpgrade() : VarChangeUpgrade<ObsidianVice>((DamageVar.defaultName, 1));

public class FakeStrikeDummyUpgrade() : VarChangeUpgrade<FakeStrikeDummy>(("ExtraDamage", 1));

public class SneckoSkullUpgrade() : VarChangeUpgrade<SneckoSkull>(("PoisonPower", 1));
