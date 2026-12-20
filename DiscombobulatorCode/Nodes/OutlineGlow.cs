using Godot;

namespace Discombobulator.DiscombobulatorCode.Nodes;

public sealed class OutlineGlow(Node host, TextureRect source, bool tintSource)
{
    public static readonly Color IdleColor = new("3fd5ff");
    public static readonly Color HoverColor = new("ffcf40");
    public static readonly Color CooldownColor = new("ff4fd8");

    private const float PulseSeconds = 0.7f;
    private const float GlowMinAlpha = 0.35f;
    private const float GlowMaxAlpha = 1.0f;
    private const float GlowMinScale = 1.05f;
    private const float GlowMaxScale = 1.3f;
    private const float SteadyAlpha = 0.8f;
    private const float SteadyScale = 1.15f;
    private const float ColorFadeSeconds = 0.12f;

    private TextureRect? _glow;
    private Tween? _pulseTween;
    private Tween? _colorTween;
    private Color _sourceSelfModulateBefore = Colors.White;

    public bool IsRunning => _glow != null;

    public void Start(Color color, bool pulse = true)
    {
        if (_glow != null || !GodotObject.IsInstanceValid(source) || source.GetParent() is not { } parent)
            return;

        if (tintSource)
        {
            _sourceSelfModulateBefore = source.SelfModulate;
            source.SelfModulate = color;
        }

        var glow = (TextureRect)source.Duplicate((int)Node.DuplicateFlags.UseInstantiation);
        glow.Name = "PulsingGlow";
        glow.UniqueNameInOwner = false;
        glow.Visible = true;
        glow.MouseFilter = Control.MouseFilterEnum.Ignore;
        glow.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        glow.SelfModulate = color;
        glow.Modulate = new Color(1, 1, 1, GlowMinAlpha);
        parent.AddChild(glow);
        parent.MoveChild(glow, source.GetIndex()); // directly behind the source
        glow.PivotOffset = glow.Size / 2;
        _glow = glow;

        Vector2 baseScale = source.Scale == Vector2.Zero ? Vector2.One : source.Scale;
        if (!pulse)
        {
            glow.Modulate = new Color(1, 1, 1, SteadyAlpha);
            glow.Scale = baseScale * SteadyScale;
            return;
        }

        glow.Scale = baseScale * GlowMinScale;

        _pulseTween = host.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _pulseTween.TweenProperty(glow, "modulate:a", GlowMaxAlpha, PulseSeconds);
        _pulseTween.Parallel().TweenProperty(glow, "scale", baseScale * GlowMaxScale, PulseSeconds);
        _pulseTween.TweenProperty(glow, "modulate:a", GlowMinAlpha, PulseSeconds);
        _pulseTween.Parallel().TweenProperty(glow, "scale", baseScale * GlowMinScale, PulseSeconds);
    }

    public void FadeTo(Color color)
    {
        if (_glow == null || !GodotObject.IsInstanceValid(_glow))
            return;

        _colorTween?.Kill();
        _colorTween = host.CreateTween().SetParallel();
        _colorTween.TweenProperty(_glow, "self_modulate", color, ColorFadeSeconds);
        if (tintSource && GodotObject.IsInstanceValid(source))
            _colorTween.TweenProperty(source, "self_modulate", color, ColorFadeSeconds);
    }

    public void Stop()
    {
        _pulseTween?.Kill();
        _pulseTween = null;
        _colorTween?.Kill();
        _colorTween = null;

        if (_glow == null)
            return;

        if (GodotObject.IsInstanceValid(_glow))
            _glow.QueueFree();
        _glow = null;

        if (tintSource && GodotObject.IsInstanceValid(source))
            source.SelfModulate = _sourceSelfModulateBefore;
    }
}