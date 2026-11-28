using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Powers.RollingEffects;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace Discombobulator.DiscombobulatorCode.Relics.Event;

[Pool(typeof(EventRelicPool))]
public abstract class MycologistRelic : CustomRelicModel
{
    public const string DebuffsKey = "Debuffs";

    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();

    protected override string PackedIconOutlinePath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();

    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DebuffListVar(this)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<MushroomPower>(), .. Debuffs(OwnerOrNull(this)).Select(p => HoverTipFactory.FromPower(p.Model))];

    protected abstract IEnumerable<RollableEffect> Debuffs(Player? player);

    private static Player? OwnerOrNull(RelicModel relic) => relic.IsMutable ? relic.Owner : null;

    private sealed class DebuffListVar(MycologistRelic relic) : StringVar(DebuffsKey)
    {
        private MycologistRelic _relic = relic;

        public override void SetOwner(AbstractModel owner)
        {
            base.SetOwner(owner);
            if (owner is MycologistRelic r)
                _relic = r;
        }

        public override string ToString()
        {
            var titles = _relic.Debuffs(OwnerOrNull(_relic)).Select(p => p.Title).Distinct().ToList();
            return titles.Count > 0
                ? string.Join(", ", titles)
                : new LocString("relics", "DISCOMBOBULATOR-MYCOLOGIST.aDebuff").GetFormattedText();
        }
    }
}

/// <summary> The Mycologist's "Prune": your Mushrooms no longer give the chosen debuff. </summary>
public sealed class PruningShears : MycologistRelic
{
    protected override IEnumerable<RollableEffect> Debuffs(Player? player) => MushroomPower.Pool.RemovedEffects(player);
}

/// <summary> The Mycologist's "Cultivate": your Mushrooms give the chosen debuff twice as often. </summary>
public sealed class SporeCulture : MycologistRelic
{
    protected override IEnumerable<RollableEffect> Debuffs(Player? player) => MushroomPower.Pool.BoostedEffects(player);
}