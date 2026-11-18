using BaseLib.Abstracts;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Godot;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public abstract class DiscombobulatorSlottedRelic(int maxCooldown, int currentCooldown, ModelId relicId) : CustomOrbModel
{
    /// <summary> The linked relic this slotted relic is associated with. </summary>
    public ModelId RelicId = relicId;
    
    public override Color DarkenedColor => new("008585");
    
    private RelicModel Relic => ModelDb.GetById<RelicModel>(RelicId);
    
    public override string? CustomIconPath => Relic.ResolvedBigIconPath;
    private const float SpriteSize = 94f * 0.35f;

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
        
        // Glass orb (almost see-through)
        string glassPath = SceneHelper.GetScenePath("orbs/orb_visuals/glass_orb");
        Node2D orbTexture = PreloadManager.Cache.GetScene(glassPath)
            .Instantiate<Node2D>(PackedScene.GenEditState.Disabled);
        new MegaSprite(orbTexture.GetNode("SpineSkeleton"))
            .GetAnimationState().SetAnimation("idle_loop");
        orbTexture.Modulate = new Color(0.8f, 0.8f, 0.8f, 0.1f);
        orbTexture.Scale = new Vector2(1.1f, 1.1f);
        container.AddChild(orbTexture);
        
        return container;
    }

    private const string CooldownTipTable = "static_hover_tips";
    private const string CooldownTipKey = "DISCOMBOBULATOR-SLOTTED_COOLDOWN";
    public const string LocTable = "slotted_relics";

    /// <summary> HoverTip that appends after OrbModel.HoverTips </summary>
    public IHoverTip CooldownHoverTip
    {
        get
        {
            var description = new LocString(CooldownTipTable, CooldownTipKey + ".description");
            description.Add("CurrentCooldown", CurrentCooldown);
            description.Add("MaxCooldown", MaxCooldown);
            return new HoverTip(new LocString(CooldownTipTable, CooldownTipKey + ".title"), description, null);
        }
    }
    
    public override decimal PassiveVal => MaxCooldown;
    public override decimal EvokeVal => CurrentCooldown;

    /// <summary> How many turns after the relic is siphoned that it can be siphoned again. 0 = no cooldown. </summary>
    public int MaxCooldown = maxCooldown;
    
    /// <summary> How many turns until the relic can be siphoned again. 0 = ready. </summary>
    public int CurrentCooldown = currentCooldown;

    public override Task BeforeTurnEndOrbTrigger(PlayerChoiceContext choiceContext)
    {
        CurrentCooldown = Math.Max(CurrentCooldown-1, 0);
        return Task.CompletedTask;
    }

    public bool IsSiphoning { get; private set; }

    public virtual async Task Siphon(PlayerChoiceContext choiceContext)
    {
        if (CurrentCooldown != 0 || IsSiphoning)
            return;

        IsSiphoning = true;
        try
        {
            using (SlottedRelicCardSource.Begin(this))
                await Passive(choiceContext, null);
        }
        finally
        {
            IsSiphoning = false;
        }

        CurrentCooldown = MaxCooldown;
    }
}