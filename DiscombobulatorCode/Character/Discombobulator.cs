using BaseLib.Abstracts;
using BaseLib.Patches.UI;
using BaseLib.Utils.NodeFactories;
using Discombobulator.DiscombobulatorCode.Audio;
using Discombobulator.DiscombobulatorCode.Cards.Basic;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Relics.Basic;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Character;

public class Discombobulator : PlaceholderCharacterModel
{
    public const string CharacterId = "Discombobulator";

    public static readonly Color Color = new("73481d");
    public static readonly Color DarkColor = new("644a0e");

    public override Color NameColor => Color;
    public override Color DialogueColor => Color;
    public override Color EnergyLabelOutlineColor => Color;
    public override Color RemoteTargetingLineColor => Color;
    public override Color RemoteTargetingLineOutline => DarkColor;
    public override Color MapDrawingColor => DarkColor;
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override int StartingHp => 65;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Strike>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Defend>(),
        ModelDb.Card<Combine>(),
        ModelDb.Card<PullTheLever>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<SidePouch>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<DiscombobulatorCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<DiscombobulatorRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<DiscombobulatorPotionPool>();
    
    public override int BaseOrbSlotCount => 3;

    /// <summary> Contraption shot, sized to the attack. See <see cref="ContraptionSfx.CurrentAttackSfx"/>. </summary>
    public override string CustomAttackSfx => ContraptionSfx.CurrentAttackSfx();

    /// <summary> Plays on the "Cast" and "PowerUp" animations (the game's PowerUpSfx is CastSfx). </summary>
    public override string CustomCastSfx => ContraptionSfx.Cast;

    /*  PlaceholderCharacterModel will utilize placeholder basegame assets for most of your character assets until you
        override all the other methods that define those assets.
        These are just some of the simplest assets, given some placeholders to differentiate your character with.
        You don't have to, but you're suggested to rename these images. */
    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override string CustomIconTexturePath => "character_icon_discombobulator.png".CharacterUiPath();
    public override string CustomIconOutlineTexturePath => "character_icon_discombobulator_outline.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_discombobulator.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_discombobulator_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_discombobulator.png".CharacterUiPath();
    public override string CustomEnergyCounterPath =>
        $"{MainFile.ResPath}/scenes/combat/energy_counters/discombobulator_energy_counter.tscn";
    public override string CustomCharacterSelectBg =>
        $"{MainFile.ResPath}/scenes/char_select/char_select_bg_discombobulator.tscn";
    public override string CustomVisualPath =>
        $"{MainFile.ResPath}/scenes/creature_visuals/discombobulator.tscn";
    public override string CustomRestSiteAnimPath =>
        $"{MainFile.ResPath}/scenes/rest_site/discombobulator_rest_site.tscn";
    public override string CustomMerchantAnimPath =>
        $"{MainFile.ResPath}/scenes/merchant/discombobulator_merchant.tscn";
    public override string CustomTrailPath =>
        $"{MainFile.ResPath}/scenes/vfx/card_trail_discombobulator.tscn";
    public override string CustomCharacterSelectTransitionPath =>
        $"{MainFile.ResPath}/materials/transitions/discombobulator_transition_mat.tres";

    /// <summary> Assets loaded with the run, so they aren't loaded again on first use in every room. </summary>
    protected override IEnumerable<string> ExtraAssetPaths =>
    [
        DiscombobulatorSlottedRelic.GlassOrbScenePath,
        ModelDb.CardPool<DiscombobulatorCardPool>().TextEnergyIconPath,
        CustomIconOutlineTexturePath,
        NRelicBasicHolder._scenePath,
    ];

    public override RelicIconData CustomYummyCookie =>
        new("yummy_cookie.png".BigRelicImagePath(), "yummy_cookie.png".RelicImagePath(), "yummy_cookie_outline.png".RelicImagePath());
}