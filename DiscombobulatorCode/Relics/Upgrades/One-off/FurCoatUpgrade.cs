using HarmonyLib;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary>
/// Marks half as many more combats (rounded up) in the current Act, on top of the ones already marked there. The base pickup effect only marks
/// rooms once per Act and can pick rooms you've already passed, so this picks unmarked rooms ahead of you instead.
/// </summary>
public class FurCoatUpgrade : RepeatPickupUpgrade<FurCoat>
{
    private static readonly Lazy<Action<FurCoat, IReadOnlyList<MapCoord>>?> SetMarkedCoords =
        UpgradePatching.Bind<Action<FurCoat, IReadOnlyList<MapCoord>>>("FurCoat's marked coords", () =>
        {
            var setCols = AccessTools.MethodDelegate<Action<FurCoat, int[]>>(AccessTools.PropertySetter(typeof(FurCoat), "FurCoatCoordCols"));
            var setRows = AccessTools.MethodDelegate<Action<FurCoat, int[]>>(AccessTools.PropertySetter(typeof(FurCoat), "FurCoatCoordRows"));
            var setIsSet = AccessTools.MethodDelegate<Action<FurCoat, bool>>(AccessTools.PropertySetter(typeof(FurCoat), "FurCoatCoordsSet"));
            return (relic, coords) =>
            {
                setCols(relic, coords.Select(c => c.col).ToArray());
                setRows(relic, coords.Select(c => c.row).ToArray());
                setIsSet(relic, true);
            };
        });

    protected override Task Repeat(FurCoat relic)
    {
        if (SetMarkedCoords.Value is not { } setMarkedCoords)
            return Task.CompletedTask;

        var runState = relic.Owner.RunState;

        // Slotting the relic leaves the old copy's marks on the map, where they no longer do anything.
        foreach (var point in runState.Map.GetAllMapPoints())
        {
            foreach (var stale in point.Quests.OfType<FurCoat>().Where(q => q.Owner == relic.Owner && !IsOwned(q)).ToList())
                point.RemoveQuest(stale);
        }

        List<MapCoord> marked = relic.FurCoatActIndex == runState.CurrentActIndex ? relic.GetMarkedCoords() ?? [] : [];
        var rooms = UnmarkedCombats(relic);
        // The mixin gives each Act, and each further upgrade in it, a different shuffle.
        rooms.UnstableShuffle(new Rng(relic.Owner, relic.Id, (ulong)(1 + runState.CurrentActIndex * 1000 + marked.Count)));
        foreach (var point in rooms.Take(Half(Combats(relic))))
        {
            marked.Add(point.coord);
            point.AddQuest(relic);
        }

        relic.FurCoatActIndex = runState.CurrentActIndex;
        setMarkedCoords(relic, marked);
        return Task.CompletedTask;
    }

    protected override LocString? UpgradeEffectText(FurCoat relic) =>
        UnmarkedCombats(relic).Count == 0 ? null : AppliedEffectText(relic);

    protected override LocString? AppliedEffectText(FurCoat relic)
    {
        var text = base.UpgradeEffectText(relic);
        text?.Add("Combats", Half(Combats(relic)));
        return text;
    }

    /// <summary> Halved by hand in <see cref="Repeat"/> and the text, which both read the relic's full number. </summary>
    protected override IEnumerable<string> HalvedVars(FurCoat relic) => [];

    protected override bool IsHalved(FurCoat relic) => true;

    private static int Combats(FurCoat relic) => relic.DynamicVars["Combats"].IntValue;

    private static List<MapPoint> UnmarkedCombats(FurCoat relic)
    {
        var runState = relic.Owner.RunState;
        int currentRow = runState.CurrentMapCoord?.row ?? -1;
        return runState.Map.GetAllMapPoints()
            .Where(p => p.PointType is MapPointType.Monster or MapPointType.Elite && p.coord.row > currentRow &&
                        !p.Quests.OfType<FurCoat>().Any(IsOwned))
            .ToList();
    }

    private static bool IsOwned(FurCoat relic) => relic.Owner.Relics.Contains(relic);
}
