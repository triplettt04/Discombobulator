using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace Discombobulator.DiscombobulatorCode.Relics.Event;

public class FairyRingSpire
{
    public static readonly SavedSpireField<RelicModel, int> CombatsUsed = new(() => 0, "DISCOMBOBULATOR-FAIRY_RING_COMBATS_USED");

    static FairyRingSpire()
    {
        CombatsUsed.CopyOnClone((_, dst, used) => CombatsUsed[dst] = used);
    }
}

[Pool(typeof(EventRelicPool))]
public abstract class FairyRingRelic : CustomRelicModel
{
    public const int TotalCombats = 3;
    private const string CombatsKey = "Combats";

    private static SavedSpireField<RelicModel, int> CombatsUsed => FairyRingSpire.CombatsUsed;

    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();

    protected override string PackedIconOutlinePath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();

    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();

    public abstract int MushroomAmount { get; }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<MushroomPower>(MushroomAmount),
        new DynamicVar(CombatsKey, TotalCombats)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<MushroomPower>()];

    private int RemainingCombats => Math.Max(TotalCombats - CombatsUsed[this], 0);

    public override bool IsUsedUp => RemainingCombats == 0;

    public override bool ShowCounter => RemainingCombats > 0;

    public override int DisplayAmount => RemainingCombats;

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (!participants.Contains(Owner.Creature) || Owner.PlayerCombatState?.TurnNumber > 1 || RemainingCombats == 0)
            return;

        Flash();
        await GiveMushrooms(choiceContext, combatState, DynamicVars[MushroomPower.Name].BaseValue);

        CombatsUsed[this]++;
        DynamicVars[CombatsKey].BaseValue = RemainingCombats;
        InvokeDisplayAmountChanged();
        if (IsUsedUp)
            Status = RelicStatus.Disabled;
    }

    protected abstract Task GiveMushrooms(PlayerChoiceContext choiceContext, ICombatState combatState, decimal amount);
}

/// <summary> Fairy Ring's "Step Inside": you start your next combats with Mushrooms on yourself. </summary>
public sealed class FairySpores : FairyRingRelic
{
    public override int MushroomAmount => 2;

    protected override Task GiveMushrooms(PlayerChoiceContext choiceContext, ICombatState combatState, decimal amount) =>
        MushroomPower.Give(choiceContext, Owner.Creature, amount, Owner.Creature, null, this);
}

/// <summary> Fairy Ring's "Harvest": enemies start your next combats with Mushrooms. </summary>
public sealed class FairyHarvest : FairyRingRelic
{
    public override int MushroomAmount => 3;

    protected override Task GiveMushrooms(PlayerChoiceContext choiceContext, ICombatState combatState, decimal amount) =>
        MushroomPower.GiveToAll(choiceContext, combatState.HittableEnemies, amount, Owner.Creature, null, this);
}
