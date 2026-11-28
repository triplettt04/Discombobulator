using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace Discombobulator.DiscombobulatorCode.Extensions;

/// <summary> Creates a saved per-player list of model ids. </summary>
public static class ModelIdListField
{
    public static SavedSpireField<Player, List<ModelId>> Create(string name) =>
        new(() => [], name)
        {
            Serializer = static (ids, writer) => writer.WriteFullModelIdList(ids),
            Deserializer = static reader => reader.ReadFullModelIdList()
        };
}