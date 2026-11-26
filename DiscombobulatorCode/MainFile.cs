using System.Runtime.CompilerServices;
using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Relics;
using System.Reflection;
using BaseLib.Config;
using BaseLib.Patches.Saves;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;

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
        
        Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly);
        BaseLib.Utils.CustomLocTableManager.Register(DiscombobulatorSlottedRelic.LocTable);

        Harmony harmony = new(ModId);

        harmony.PatchAll(assembly);

        ModConfigRegistry.Register(ModId, new DiscombobulatorConfig());
        
        foreach (var field in new[] { SlottedRelicsSpire.SlottedRelics, SlottedRelicsSpire.RestSiteTally })
        {
            field.Serializer = static (ids, writer) => writer.WriteFullModelIdList(ids);
            field.Deserializer = static reader => reader.ReadFullModelIdList();
        }

        ExtendedSaveTypes.RegisterListSaveType<ModelId>();

        RuntimeHelpers.RunClassConstructor(typeof(FairyRingSpire).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(MushroomPower).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(HerbPower).TypeHandle);
        
        RunManager.Instance.RoomEntered += SlottedRelicCatalog.UnslotAllIfNoAccess;
    }
}