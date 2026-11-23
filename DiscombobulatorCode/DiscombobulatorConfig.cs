using BaseLib.Config;

namespace Discombobulator.DiscombobulatorCode;

[ConfigHoverTipsByDefault]
public class DiscombobulatorConfig : SimpleModConfig
{
    /// <summary> Adds "(base + bonus)" after modified Damage and Block numbers in card text (VerboseCardNumberPatch). </summary>
    [ConfigSection("Cards")]
    public static bool ShowValueBreakdown { get; set; } = true;

    /// <summary> Shows the Damage/Block tabs on the side of cards (CardValueTabs). </summary>
    [ConfigSection("Cards")]
    public static bool ShowValueTabs { get; set; } = true;

    /// <summary> Shows the die on cards that have Reroll (RerollOverlay). </summary>
    [ConfigSection("Cards")]
    public static bool ShowRerollDie { get; set; } = true;
}
