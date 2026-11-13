using System.Reflection;
using BaseLib.Patches.Saves;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace Discombobulator.DiscombobulatorCode;

//You're recommended but not required to keep all your code in this package and all your assets in the Discombobulator folder.
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "Discombobulator"; //Used for resource filepath
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } =
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        //If you want to use scripts defined in your mod for Godot scenes, uncomment the following line.
        //Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly);

        Harmony harmony = new(ModId);

        harmony.PatchAll(assembly);
        
        var field = SlottedRelicsSpire.SlottedRelics;
        field.Serializer = static (ids, writer) => writer.WriteFullModelIdList(ids);
        field.Deserializer = static reader => reader.ReadFullModelIdList();

        ExtendedSaveTypes.RegisterListSaveType<ModelId>();
    }
}