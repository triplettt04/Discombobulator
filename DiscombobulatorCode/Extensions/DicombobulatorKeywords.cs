using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Discombobulator.DiscombobulatorCode.Extensions;

public static class DiscombobulatorKeywords
{
    [CustomEnum("Transfer")] public static CardKeyword Transfer;
    [CustomEnum("Reroll")] public static CardKeyword Reroll;
    [CustomEnum("Siphon")] public static CardKeyword Siphon;
    [CustomEnum("Slotted")] public static CardKeyword Slotted;
    [CustomEnum("Cooldown")] public static CardKeyword Cooldown;
}