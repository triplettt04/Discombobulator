using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers;

/// <summary>
/// A power that shows the icons of the relic <typeparamref name="TRelic"/> instead of images of its own, so the mod
/// doesn't ship copies of the base game's relic art. The relic is copied for the power's owner, so relics whose icon
/// depends on who owns them (Yummy Cookie, which picks it from the character) show the owner's version.
/// </summary>
public abstract class RelicIconPower<TRelic> : DiscombobulatorPower where TRelic : RelicModel
{
    private Player? _iconPlayer;
    private RelicModel? _iconRelic;

    private RelicModel IconRelic
    {
        get
        {
            var player = IsMutable ? Owner?.Player : null;
            if (player == null)
                return ModelDb.Relic<TRelic>();

            if (_iconRelic == null || _iconPlayer != player)
            {
                _iconRelic = SlottedRelicCatalog.RelicForDisplay(player, ModelDb.GetId<TRelic>());
                _iconPlayer = player;
            }

            return _iconRelic;
        }
    }

    public override string CustomPackedIconPath => IconRelic.PackedIconPath;
    public override string CustomBigIconPath => IconRelic.ResolvedBigIconPath;
}
