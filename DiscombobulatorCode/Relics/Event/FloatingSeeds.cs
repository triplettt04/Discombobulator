using BaseLib.Utils;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Event;

public class FloatingSeedsSpire
{
    public static readonly SavedSpireField<RelicModel, int> CombatsUsed = new(() => 0, "DISCOMBOBULATOR-FLOATING_SEEDS_COMBATS_USED");

    static FloatingSeedsSpire()
    {
        CombatsUsed.CopyOnClone((_, dst, used) => CombatsUsed[dst] = used);
    }
}

/// <summary> High Vegetation's "Cut": at the start of your next combats, EVERYONE (enemies included) eats Herbs. </summary>
public sealed class FloatingSeeds : DiscombobulatorRelic
{
    public const int TotalCombats = 3;
    public const string CombatsKey = "Combats";

    private static SavedSpireField<RelicModel, int> CombatsUsed => FloatingSeedsSpire.CombatsUsed;

    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<HerbPower>(1),
        new DynamicVar(CombatsKey, TotalCombats)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<HerbPower>()];

    public int RemainingCombats => Math.Max(TotalCombats - CombatsUsed[this], 0);

    public override bool IsUsedUp => RemainingCombats == 0;

    public override bool ShowCounter => RemainingCombats > 0;

    public override int DisplayAmount => RemainingCombats;

    /// <summary> Gives back all of the relic's combats (its upgrade). A spent relic comes back. </summary>
    public void ResetCombats()
    {
        CombatsUsed[this] = 0;
        RefreshCounter();
        if (Status == RelicStatus.Disabled)
            Status = RelicStatus.Normal;
    }

    private void RefreshCounter()
    {
        DynamicVars[CombatsKey].BaseValue = RemainingCombats;
        InvokeDisplayAmountChanged();
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (!participants.Contains(Owner.Creature) || Owner.PlayerCombatState?.TurnNumber > 1 || RemainingCombats == 0)
            return;

        Flash();
        await HerbPower.GiveToAll(
            choiceContext,
            combatState.Creatures.Where(c => c.IsAlive && !c.IsPet).ToList(),
            DynamicVars[HerbPower.Name].BaseValue,
            Owner.Creature,
            null, this);

        CombatsUsed[this]++;
        RefreshCounter();
        if (IsUsedUp)
            Status = RelicStatus.Disabled;
    }
}
