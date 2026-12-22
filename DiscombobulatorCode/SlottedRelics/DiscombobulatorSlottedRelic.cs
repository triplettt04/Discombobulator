using BaseLib.Abstracts;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Vars;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public abstract class DiscombobulatorSlottedRelic(int maxCooldown, int currentCooldown, ModelId relicId) : CustomOrbModel
{
    public ModelId RelicId = relicId;

    /// <summary>
    /// The player this instance describes, for relics whose text depends on the player's run state (e.g. their
    /// Mushroom pool). Set by <see cref="SlottedRelicCatalog.Create(ModelId, Player?)"/>; in combat it's the Owner.
    /// </summary>
    public Player? ForPlayer;

    /// <summary> The owner in combat, otherwise <see cref="ForPlayer"/> (null on canonical instances). </summary>
    public Player? DescribedPlayer => IsMutable && _owner != null ? _owner : ForPlayer;
    
    public override Color DarkenedColor => new("008585");
    
    private RelicModel Relic => DescribedPlayer is { } player
        ? SlottedRelicCatalog.RelicForDisplay(player, RelicId)
        : ModelDb.GetById<RelicModel>(RelicId);
    
    public override string? CustomIconPath => Relic.ResolvedBigIconPath;
    private const float SpriteSize = 94f * 0.35f;

    public static string GlassOrbScenePath => SceneHelper.GetScenePath("orbs/orb_visuals/glass_orb");

    public override Node2D? CreateCustomSprite()
    {
        var container = new Node2D();
        
        //Relic image
        var texture = Relic.Icon;
        var textureSize = texture?.GetSize() ?? Vector2.One;
        var relicSprite = new Sprite2D
        {
            Texture = texture,
            Scale = Vector2.One * (SpriteSize / Mathf.Max(1f, Mathf.Max(textureSize.X, textureSize.Y)))
        };
        container.AddChild(relicSprite);
        
        // Glass orb SpineSkeleton
        Node2D glassOrb = PreloadManager.Cache.GetScene(GlassOrbScenePath)
            .Instantiate<Node2D>(PackedScene.GenEditState.Disabled);
        var skeleton = glassOrb.GetNode<Node2D>("SpineSkeleton");
        glassOrb.RemoveChild(skeleton);
        glassOrb.QueueFree();

        skeleton.Owner = null;
        skeleton.Modulate = new Color(0.8f, 0.8f, 0.8f, 0.1f);
        skeleton.Scale *= 1.1f;
        container.AddChild(skeleton);
        new MegaSprite(skeleton).GetAnimationState().SetAnimation("idle_loop");

        return container;
    }

    public override string? CustomChannelSfx => "event:/sfx/characters/defect/defect_glass_channel";

    public const string LocTable = "slotted_relics";

    public IEnumerable<IHoverTip> ExtraTips => ExtraHoverTips;

    public LocString? Note => LocString.GetIfExists(LocTable, Id.Entry + ".note");

    public override decimal PassiveVal => MaxCooldown;
    public override decimal EvokeVal => CurrentCooldown;

    public const string MaxCooldownKey = "MaxCooldown";
    public const string RepeatKey = RepeatVar.defaultName;
    
    protected virtual IEnumerable<DynamicVar> CanonicalVars => [];
    private DynamicVarSet? _dynamicVars;

    public DynamicVarSet DynamicVars
    {
        get
        {
            if (_dynamicVars != null)
                return _dynamicVars;
            _dynamicVars = new DynamicVarSet(CanonicalVars.Append(new DynamicVar(MaxCooldownKey, maxCooldown)));
            _dynamicVars.InitializeWithOwner(this);
            return _dynamicVars;
        }
    }

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _dynamicVars = DynamicVars.Clone(this);
    }

    /// <summary> How many turns after the relic is siphoned that it can be siphoned again. 0 = no cooldown. Int.MaxValue = infinite </summary>
    public int MaxCooldown
    {
        get => DynamicVars[MaxCooldownKey].IntValue;
        set => DynamicVars[MaxCooldownKey].BaseValue = value;
    }

    public bool HasInfiniteCooldown => MaxCooldown >= 100; 

    public int RepeatCount => DynamicVars.TryGetValue(RepeatKey, out var repeat) ? Amount(repeat) : 1;

    /// <summary> Permanently triggers twice per Siphon (Rusted Workbench). Set by <see cref="SlottedRelicModifications.Apply"/>. </summary>
    public bool IsDoubled;

    private int BaseTriggerCount => IsDoubled ? 2 : 1;

    /// <summary> Times a siphon fires its effect (Déjà Vu etc.); outside combat only the relic's own count. </summary>
    public int TriggerCount => TriggerCountWithModifiers(out _);

    private int TriggerCountWithModifiers(out List<DiscombobulatorHooks.SiphonModifier> modifiers)
    {
        if (!IsMutable || Owner?.Creature.CombatState == null)
        {
            modifiers = [];
            return BaseTriggerCount;
        }
        return DiscombobulatorHooks.ModifySiphonTriggerCount(this, BaseTriggerCount, out modifiers);
    }

    /// <summary> Total effect runs per siphon: triggers × Repeat. Shown on every relic as "Repeat this N-1 times." </summary>
    public int TimesPerSiphon => TriggerCount * RepeatCount;

    private const string RepeatsKey = "Repeats";
    private const string TimesDescriptionKey = "DISCOMBOBULATOR-SLOTTED_TIMES";

    /// <summary> Whether "increase the effect of your Siphons" style modifiers apply to this var. </summary>
    protected virtual bool IsScaling(DynamicVar dynamicVar) =>
        dynamicVar.Name != MaxCooldownKey && dynamicVar is not OptionsVar;

    /// <summary>
    /// Shows <paramref name="options"/> on the choose-a-card screen once per <see cref="PicksVar"/>, removing each
    /// chosen card, so "Choose 2 of 3" takes two different cards. Stops early on skip or when no options are left.
    /// </summary>
    protected async Task<List<CardModel>> ChooseCards(PlayerChoiceContext choiceContext, List<CardModel> options, bool canSkip)
    {
        var chosen = new List<CardModel>();
        int picks = Amount(DynamicVars.Picks());
        for (int i = 0; i < picks && options.Count > 0; i++)
        {
            var card = await CardSelectCmd.FromChooseACardScreen(choiceContext, options, Owner, canSkip);
            if (card == null)
                break;
            options.Remove(card);
            chosen.Add(card);
        }
        return chosen;
    }

    /// <summary> The value to use when the relic is siphoned: base value (incl. upgrades) plus combat modifiers. </summary>
    protected int Amount(DynamicVar dynamicVar) => (int)ModifiedValue(dynamicVar);

    private decimal ModifiedValue(DynamicVar dynamicVar)
    {
        var combatState = IsMutable ? Owner?.Creature.CombatState : null;
        return combatState != null && IsScaling(dynamicVar)
            ? DiscombobulatorHooks.ModifySlottedRelicVar(combatState, this, dynamicVar, dynamicVar.BaseValue)
            : dynamicVar.BaseValue;
    }

    /// <summary>
    /// Resets every var to its base value, then writes the combat-modified value into PreviewValue so
    /// <c>:diff()</c> shows it green/red.
    /// </summary>
    public void RecalculateVars()
    {
        foreach (var dynamicVar in DynamicVars.Values)
        {
            dynamicVar.ResetToBase();
            dynamicVar.PreviewValue = ModifiedValue(dynamicVar);
        }
    }

    /// <summary> Description with this relic's vars filled in. </summary>
    public LocString DynamicDescription
    {
        get
        {
            RecalculateVars();
            var description = Description;
            DynamicVars.AddTo(description);
            description.Add(new IfUpgradedVar(IsUpgraded ? UpgradeDisplay.Upgraded : UpgradeDisplay.Normal));

            if ((IsMutable ? Owner : null)?.Character.CardPool is { } pool)
            {
                string prefix = EnergyIconHelper.GetPrefix(pool);
                description.Add("energyPrefix", prefix);
                foreach (var energyVar in description.Variables.Values.OfType<EnergyVar>())
                    energyVar.ColorPrefix = prefix;
            }

            if (DescribedPlayer is { } player)
            {
                var preview = new LocString(LocTable, Id.Entry + ".preview");
                if (AddPreviewVars(preview, player))
                {
                    var withPreview = new LocString(LocTable, "DISCOMBOBULATOR-SLOTTED_PREVIEW");
                    withPreview.Add("Description", description);
                    withPreview.Add("Preview", preview);
                    description = withPreview;
                }
            }

            // Repeat and triggers both show as one "Repeat this N times." line.
            var repeats = new DynamicVar(RepeatsKey, (DynamicVars.TryGetValue(RepeatKey, out var repeat) ? repeat.BaseValue : 1) - 1)
            {
                PreviewValue = TimesPerSiphon - 1
            };
            var wrapped = new LocString(LocTable, TimesDescriptionKey);
            wrapped.Add("Description", description);
            wrapped.Add(repeats);
            return wrapped;
        }
    }

    /// <summary>
    /// For relics whose Siphon depends on game state (cards in Hand, rest sites, turn number...): adds the vars of the
    /// "&lt;Id&gt;.preview" line for <paramref name="player"/> and returns true. Return false to show no line, e.g. out
    /// of combat for relics that count combat state. Values are per trigger, like the rest of the description.
    /// </summary>
    protected virtual bool AddPreviewVars(LocString preview, Player player) => false;

    /// <summary> Times this slotted relic has been upgraded. Persisted per player by <see cref="SlottedRelicUpgrades"/>. </summary>
    public int UpgradeLevel { get; private set; }

    public virtual int MaxUpgradeLevel => 1;

    public bool IsUpgradable => UpgradeLevel < MaxUpgradeLevel;

    public bool IsUpgraded => UpgradeLevel > 0;

    protected T UpgradeIfRelicUpgraded<T>(T card) where T : CardModel
    {
        if (IsUpgraded)
            CardCmd.Upgrade(card);
        return card;
    }

    /// <summary>
    /// Upgrades combat cards with the upgrade visual. Cards in the Hand flash on their own; any upgraded elsewhere
    /// (Draw, Discard...) are previewed together on screen, like the base Stone Cracker.
    /// </summary>
    protected static void UpgradeWithPreview(IEnumerable<CardModel> cards)
    {
        var upgraded = cards.Where(c => c.IsUpgradable).ToList();
        if (upgraded.Count == 0)
            return;

        CardCmd.Upgrade(upgraded, CardPreviewStyle.HorizontalLayout);

        var offScreen = upgraded.Where(c => c.Pile?.Type is not PileType.Hand).ToList();
        if (offScreen.Count > 0)
            // Horizontal runs offscreen past five cards; Messy stacks any number.
            CardCmd.Preview(offScreen, style: offScreen.Count > 5 ? CardPreviewStyle.MessyLayout : CardPreviewStyle.HorizontalLayout);
    }

    protected void UpgradeRandomInHandPermanently(Func<CardModel, bool> filter)
    {
        var cards = PileType.Hand.GetPile(Owner).Cards.Where(c => c.IsUpgradable && filter(c)).ToList();
        if (cards.Count == 0)
            return;

        var card = Owner.RunState.Rng.CombatCardSelection.NextItem(cards)!;
        CardCmd.Upgrade(card);
        if (card.DeckVersion is { IsUpgradable: true } deckCard)
            CardCmd.Upgrade(deckCard, CardPreviewStyle.None);
    }

    /// <summary>
    /// Applies one upgrade level. Default: reduce max cooldown by 1 (relics without a cooldown do nothing).
    /// Override to upgrade the relic's own vars, e.g. <c>DynamicVars.Gold.UpgradeValueBy(5)</c>.
    /// </summary>
    protected virtual void OnUpgrade()
    {
        var upgraded = false;
        foreach (var dynamicVar in DynamicVars.Values)
        {
            var upgradeValue = _upgradeValues(dynamicVar, true);
            if (upgradeValue != 0)
            {
                dynamicVar.UpgradeValueBy(upgradeValue);
                upgraded = true;
            }
        }
        if (!upgraded && MaxCooldown > 0 && !HasInfiniteCooldown)
            DynamicVars[MaxCooldownKey].UpgradeValueBy(-1);
        
        //If it has no DynamicVars and no relevant upgrade to Cooldown, nothing to do.
    }

    private static decimal _upgradeValues(DynamicVar var, bool isSlotted)
    {
        if (var is StringVar or CalculationBaseVar or CalculatedDamageVar or CalculatedBlockVar)
            return 0;
            
        decimal upgradeValue = 0;
        switch (var.Name)
        {
            case DamageVar.defaultName:
                upgradeValue = 3;
                break;
            case BlockVar.defaultName:
            case ExtraDamageVar.defaultName:
                upgradeValue = 2;
                break;
            case ForgeVar.defaultName:
            case GoldVar.defaultName:
                upgradeValue = 5;
                break;
            case MaxCooldownKey:
            case OptionsVar.Key:
            case PotionsVar.Key:
            case "Discard":
            case "Copies":
            case "EnergyThreshold":
            case "DamageThreshold":
            case "ExhaustAmount":
                break;
            case "VigorPower":
            case "PoisonPower":
            case "MysticLighterPower":
            case "ThornsPower": 
            case "PlatingPower":
                upgradeValue = 2;
                break;
            case "DamageDecrease":
                upgradeValue = (decimal)-0.25;
                break;
            case "GoldIncrease":
                upgradeValue = (decimal)0.25;
                break;
            case "Discount":
            case "HpThreshold":
                upgradeValue = 25;
                break;
            default: 
                //Including Power, Cards, Heal, Energy, Repeat, MaxHp, Siphon, Cooldown, Multiplier, CalculationExtra (ExtraBlock)
                //Picks
                upgradeValue = 1;
                break;
        }

        return upgradeValue;
    }

    /// <summary> Upgrades this instance once. Does not persist; use <see cref="RelicUpgrades.Upgrade(MegaCrit.Sts2.Core.Entities.Players.Player, ModelId)"/> for that. </summary>
    public void UpgradeInternal()
    {
        AssertMutable();
        if (!IsUpgradable)
            return;

        UpgradeLevel++;
        OnUpgrade();
        DynamicVars.FinalizeUpgrade();
        CurrentCooldown = Math.Min(CurrentCooldown, MaxCooldown);
    }

    /// <summary> Upgrades a fresh instance up to <paramref name="level"/> (capped at <see cref="MaxUpgradeLevel"/>). </summary>
    public void ApplyUpgradeLevels(int level)
    {
        for (int i = UpgradeLevel; i < level && IsUpgradable; i++)
            UpgradeInternal();
    }

    /// <summary>
    /// Upgrades the normal (unslotted) relic once. This is the fallback for relics without a hand-picked
    /// <see cref="Relics.Upgrades.CustomRelicUpgrade"/>; write one of those to customize a relic's upgrade.
    /// </summary>
    public void UpgradeRelic(RelicModel relic, int newLevel)
    {
        foreach (var dynamicVar in relic.DynamicVars.Values)
        {
            var upgradeValue = _upgradeValues(dynamicVar, false);
            if (upgradeValue != 0)
            {
                dynamicVar.UpgradeValueBy(upgradeValue);
            }
        }
    }

    /// <summary> How many turns until the relic can be siphoned again. 0 = ready. </summary>
    public int CurrentCooldown = currentCooldown;

    public override Task BeforeTurnEndOrbTrigger(PlayerChoiceContext choiceContext)
    {
        if(!HasInfiniteCooldown)
            CurrentCooldown = Math.Max(CurrentCooldown-1, 0);
        return Task.CompletedTask;
    }

    public bool IsSiphoning { get; private set; } 
    
    /// <param name="pick">How the relic was picked, for analytics (<see cref="Analytics.ModAnalytics.SiphonPick"/>).</param>
    public virtual async Task Siphon(PlayerChoiceContext choiceContext, AbstractModel? source = null, bool ignoreCooldown = false,
        string pick = Analytics.ModAnalytics.SiphonPick.Direct)
    {
        if ((!ignoreCooldown && CurrentCooldown != 0) || IsSiphoning)
            return;

        var entry = ModCombatHistory.Siphoned(this, Owner, source, pick);

        IsSiphoning = true;
        using (SlottedRelicHighlight.HoldSiphon(this))
        {
            try
            {
                await ContraptionAnim.Play(Owner, ContraptionAnim.Siphon, 0.4f);
                if (Owner?.Creature is { } creature)
                    ContraptionSockets.For(creature)?.Flash(this);

                int triggers = TriggerCountWithModifiers(out var triggerModifiers);
                if (IsDoubled)
                    Analytics.ModAnalytics.SiphonExtraTriggers(Owner, RelicId, "doubled", 1);
                foreach (var (model, change) in triggerModifiers)
                    Analytics.ModAnalytics.SiphonExtraTriggers(Owner, RelicId, Analytics.ModAnalytics.SourceLabel(model), change);
                await DiscombobulatorHooks.AfterModifyingSiphonTriggerCount(choiceContext, this, triggerModifiers);

                using (SlottedRelicCardSource.Begin(this))
                {
                    for (int trigger = 0; trigger < triggers; trigger++)
                    {
                        int repeats = RepeatCount;
                        for (int i = 0; i < repeats; i++)
                        {
                            await Passive(choiceContext, null);
                            InvokeExecutionFinished();
                        }
                    }
                }
            }
            finally
            {
                IsSiphoning = false;
            }
        }

        if (entry == null)
        {
            CurrentCooldown = MaxCooldown;
            return;
        }

        CurrentCooldown = DiscombobulatorHooks.ModifySiphonCooldown(entry, MaxCooldown, out var cooldownModifiers);
        entry.CooldownApplied = CurrentCooldown;
        foreach (var (model, change) in cooldownModifiers)
            Analytics.ModAnalytics.SiphonCooldownModified(Owner, RelicId, model, change, HasInfiniteCooldown);
        
        SlottedRelicNodes.FindOrb(this)?.UpdateVisuals(isEvoking: false);

        await DiscombobulatorHooks.AfterModifyingSiphonCooldown(choiceContext, entry, cooldownModifiers);
        await DiscombobulatorHooks.AfterSiphoned(choiceContext, entry);
    }
}