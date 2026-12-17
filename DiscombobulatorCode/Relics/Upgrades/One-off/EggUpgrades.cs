using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary>
/// Eggs can be upgraded any number of times; each upgrade immediately Upgrades 3 random matching cards already in
/// your Deck.
/// </summary>
public abstract class EggUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    public const int CardsPerUpgrade = 3;

    protected abstract CardType CardType { get; }

    public override int MaxLevel => int.MaxValue;

    protected override Task OnUpgraded(TRelic relic, int newLevel)
    {
        var candidates = relic.Owner.Deck.Cards.Where(c => c.Type == CardType && c.IsUpgradable).ToList();
        var rng = relic.Owner.PlayerRng.NonCombatGeneration;
        var picked = new List<CardModel>();
        while (picked.Count < CardsPerUpgrade && candidates.Count > 0)
        {
            CardModel card = rng.NextItem(candidates)!;
            candidates.Remove(card);
            picked.Add(card);
        }
        if (picked.Count > 0)
        {
            relic.Flash();
            CardCmd.Upgrade(picked, CardPreviewStyle.HorizontalLayout);
        }
        return Task.CompletedTask;
    }

    protected override LocString? UpgradeEffectText(TRelic relic)
    {
        var text = base.UpgradeEffectText(relic);
        text?.Add("Cards", CardsPerUpgrade);
        return text;
    }
}

public class FrozenEggUpgrade : EggUpgrade<FrozenEgg>
{
    protected override CardType CardType => CardType.Power;
}

public class MoltenEggUpgrade : EggUpgrade<MoltenEgg>
{
    protected override CardType CardType => CardType.Attack;
}

public class ToxicEggUpgrade : EggUpgrade<ToxicEgg>
{
    protected override CardType CardType => CardType.Skill;
}
