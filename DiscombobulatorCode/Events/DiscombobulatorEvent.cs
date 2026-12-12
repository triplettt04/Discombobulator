using BaseLib.Abstracts;
using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Events;

public abstract class DiscombobulatorEvent(string fallbackPortrait) : CustomEventModel
{
    protected string Key => Id.Entry;
    protected string Options => Key + ".pages.INITIAL.options.";

    protected Player Player => Owner!;

    public override string? CustomInitialPortraitPath
    {
        get
        {
            string path = Path.Join(MainFile.ResPath, "images", "events", Id.Entry.RemovePrefix().ToLowerInvariant() + ".png");
            return ResourceLoader.Exists(path) ? path : ImageHelper.GetImagePath($"events/{fallbackPortrait}.png");
        }
    }

    public override bool IsAllowed(IRunState runState) => HasDiscombobulator(runState);

    protected LocString Page(string page) => L10NLookup($"{Key}.pages.{page}.description");

    protected Task Leave()
    {
        SetEventFinished(Page("LEAVE"));
        return Task.CompletedTask;
    }

    /// <summary> Records a second-level pick inside the event (which relic or card an option acted on) for analytics. </summary>
    protected void TallyPick(string choice, ModelId? target) => Analytics.ModAnalytics.EventPick(Owner, Id, choice, target);

    /// <summary> Records a second-level pick whose outcome isn't a model (e.g. a roll result) for analytics. </summary>
    protected void TallyPick(string choice, string detail) => Analytics.ModAnalytics.EventPick(Owner, Id, choice, detail);

    protected static string RelicTitle(ModelId relicId) => ModelDb.GetById<RelicModel>(relicId).Title.GetFormattedText();

    public static bool HasDiscombobulator(IRunState? runState) =>
        runState?.Players.Any(SlottedRelicCatalog.IsDiscombobulator) ?? false;

    public static (CardType Type, CardRarity Rarity) RollReroll(Rng rng)
    {
        var type = rng.NextInt(2) == 0 ? CardType.Attack : CardType.Skill;
        int roll = rng.NextInt(6);
        var rarity = roll < 3 ? CardRarity.Common : roll < 5 ? CardRarity.Uncommon : CardRarity.Rare;
        return (type, rarity);
    }

    /// <summary>
    /// Shows <paramref name="showLocal"/> to <paramref name="player"/> and syncs the picked index to everyone else
    /// (same as MerchantServiceEntry.ChooseIndex). Null means the player backed out.
    /// </summary>
    public static async Task<int?> ChooseIndex(Player player, Func<Task<int?>> showLocal)
    {
        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(player);

        if (LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay)
        {
            int? index = null;
            try
            {
                index = await showLocal();
            }
            catch (Exception e)
            {
                Log.Error("Discombobulator event: relic pick failed: " + e);
            }
            synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndex(index));
            return index;
        }

        return (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndexOrNull();
    }
}
