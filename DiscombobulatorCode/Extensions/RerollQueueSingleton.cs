using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Extensions;

public class RerollQueueSingleton() : CustomSingletonModel(HookType.Combat)
{
    public static List<CardModel> StartInDeck = new();
    public static List<CardModel> AddToDeck = new();
    public static List<CardModel> RemoveFromDeck = new();
}