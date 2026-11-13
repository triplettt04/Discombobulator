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
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public abstract class DiscombobulatorSlottedRelic(int maxCooldown, int currentCooldown, ModelId relicId) : CustomOrbModel
{
    /// <summary> The linked relic this slotted relic is associated with. </summary>
    public ModelId RelicId = relicId;
    
    public override Color DarkenedColor => new("008585");
    
    public override string? CustomIconPath => ModelDb.GetById<RelicModel>(RelicId).IconPath;
    
    public override Node2D? CreateCustomSprite()
    {
        var container = new Node2D();
        
        //Relic image
        var relicSprite = new Sprite2D
        {
            Texture = ResourceLoader.Load<Texture2D>(CustomIconPath),
            Scale = new Vector2(0.35f, 0.35f)
        };
        container.AddChild(relicSprite);
        
        // Glass orb (almost see-through)
        string darkPath = SceneHelper.GetScenePath("orbs/orb_visuals/glass_orb");
        Node2D orbTexture = PreloadManager.Cache.GetScene(darkPath)
            .Instantiate<Node2D>(PackedScene.GenEditState.Disabled);
        new MegaSprite(orbTexture.GetNode("SpineSkeleton"))
            .GetAnimationState().SetAnimation("idle_loop");
        orbTexture.Modulate = new Color(0.8f, 0.8f, 0.8f, 0.1f);
        orbTexture.Scale = new Vector2(1.1f, 1.1f);
        container.AddChild(orbTexture);
        
        // Add hidden glow
        var glow = new Sprite2D
        {
            Name = "glow",
            Texture = relicSprite.Texture,
            Scale = relicSprite.Scale * 1.2f,
            Modulate = new Color(0.35f, 0.8f, 1.0f, 0.7f),
            Visible = false,
            Material = new CanvasItemMaterial
            {
                BlendMode = CanvasItemMaterial.BlendModeEnum.Add
            }
        };
        container.AddChild(glow); // Draw above the other visuals.
        
        //Add click target
        var clickArea = new Area2D
        {
            InputPickable = true,
            CollisionLayer = 1,
            CollisionMask = 0
        };

        var hitShape = new CollisionShape2D
        {
            Shape = new RectangleShape2D
            {
                Size = relicSprite.Texture.GetSize() * relicSprite.Scale * 1.2f
            }
        };
        clickArea.AddChild(hitShape);
        container.AddChild(clickArea);

        clickArea.InputEvent += (viewport, @event, shapeIndex) =>
        {
            if (@event is InputEventMouseButton mouse
                && mouse.ButtonIndex == MouseButton.Left
                && mouse.Pressed)
            {
                SiphonCmd.SelectedRelic(this);
            }
        };
        
        return container;
    }
    
    public override decimal PassiveVal => ModifyOrbValue(MaxCooldown);
    
    public override decimal EvokeVal => ModifyOrbValue(CurrentCooldown);

    // public new const string locTable = "slotted_relics";
    //
    // public new LocString Title => new(locTable, Id.Entry + ".title");
    //
    // public new LocString Description => new(locTable, Id.Entry + ".description");
    //
    // public new bool HasSmartDescription => LocString.Exists(locTable, SmartDescriptionLocKey);
    //
    // public new string SmartDescriptionLocKey => Id.Entry + ".smartDescription";

    /// <summary> How many turns after the relic is siphoned that it can be siphoned again. 0 = no cooldown. </summary>
    public int MaxCooldown = maxCooldown;
    
    /// <summary> How many turns until the relic can be siphoned again. 0 = ready. </summary>
    public int CurrentCooldown = currentCooldown;

    public override Task BeforeTurnEndOrbTrigger(PlayerChoiceContext choiceContext)
    {
        CurrentCooldown = Math.Max(CurrentCooldown-1, 0);
        return Task.CompletedTask;
    }

    public virtual async Task Siphon(PlayerChoiceContext choiceContext)
    {
        if (CurrentCooldown != 0)
            return;
        
        await Passive(choiceContext, null);
        CurrentCooldown = MaxCooldown;
    }
}