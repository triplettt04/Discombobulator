using Godot;

namespace Discombobulator.DiscombobulatorCode.Extensions;

//Mostly utilities to get asset paths.
public static class StringExtensions
{
    public static string ImagePath(this string path)
    {
        return Path.Join(MainFile.ResPath, "images", path);
    }

    public static string CardImagePath(this string path)
    {
        path = Path.Join(MainFile.ResPath, "images", "card_portraits", path);
        if (ResourceLoader.Exists(path)) return path;

        MainFile.Logger.Info("Could not find card image path: " + path);
        return Path.Join(MainFile.ResPath, "images", "card_portraits", "card.png");
    }
    
    public static string? BigCardImagePath(this string path)
    {
        path = Path.Join(MainFile.ResPath, "images", "card_portraits", "big", path);
        return ResourceLoader.Exists(path) ? path : null;
    }

    public static string PowerImagePath(this string path)
    {
        path = Path.Join(MainFile.ResPath, "images", "powers", path);
        if (ResourceLoader.Exists(path)) return path;

        MainFile.Logger.Info("Could not find power image path: " + path);
        return Path.Join(MainFile.ResPath, "images", "powers", "power.png");
    }

    public static string BigPowerImagePath(this string path)
    {
        path = Path.Join(MainFile.ResPath, "images", "powers", "big", path);
        if (ResourceLoader.Exists(path)) return path;

        MainFile.Logger.Info("Could not find big power image path: " + path);
        return Path.Join(MainFile.ResPath, "images", "powers", "big", "power.png");
    }

    public static string RelicImagePath(this string path)
    {
        path = Path.Join(MainFile.ResPath, "images", "relics", path);
        if (ResourceLoader.Exists(path)) return path;

        MainFile.Logger.Info("Could not find relic image path: " + path);
        return Path.Join(MainFile.ResPath, "images", "relics", "relic.png");
    }

    public static string BigRelicImagePath(this string path)
    {
        path = Path.Join(MainFile.ResPath, "images", "relics", "big", path);
        if (ResourceLoader.Exists(path)) return path;

        MainFile.Logger.Info("Could not find big relic image path: " + path);
        return Path.Join(MainFile.ResPath, "images", "relics", "big", "relic.png");
    }

    /// <summary>Packed potion sprite: images/atlases/potion_atlas.sprites/{name}.tres</summary>
    public static string PotionImagePath(this string name)
    {
        var path = Path.Join(MainFile.ResPath, "images", "atlases", "potion_atlas.sprites", name + ".tres");
        if (ResourceLoader.Exists(path)) return path;

        MainFile.Logger.Info("Could not find potion image path: " + path);
        return Path.Join(MainFile.ResPath, "images", "potions", "potion.png");
    }

    /// <summary>Potion outline sprite: images/atlases/potion_outline_atlas.sprites/{name}.tres</summary>
    public static string PotionOutlineImagePath(this string name)
    {
        var path = Path.Join(MainFile.ResPath, "images", "atlases", "potion_outline_atlas.sprites", name + ".tres");
        if (ResourceLoader.Exists(path)) return path;

        MainFile.Logger.Info("Could not find potion outline path: " + path);
        return Path.Join(MainFile.ResPath, "images", "potions", "outline", "potion.png");
    }

    /// <summary>Large potion image: images/potions/large/{name}.png. Null lets the game use its missing-potion art.</summary>
    public static string? LargePotionImagePath(this string name)
    {
        var path = Path.Join(MainFile.ResPath, "images", "potions", "large", name + ".png");
        return ResourceLoader.Exists(path) ? path : null;
    }

    public static string CharacterUiPath(this string path)
    {
        return Path.Join(MainFile.ResPath, "images", "charui", path);
    }
}