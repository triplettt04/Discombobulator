using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Players;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class RuinedHelmetSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<RuinedHelmet>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MultiplierVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var gain = StrengthGain(Owner);
        if (gain <= 0)
            return;
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, gain, Owner.Creature, null);
    }

    /// <summary> Strength added by multiplying; 0 when Strength isn't positive. </summary>
    private int StrengthGain(Player player)
    {
        var strength = player.Creature.GetPower<StrengthPower>()?.Amount ?? 0;
        return strength <= 0 ? 0 : strength * (Amount(DynamicVars.Multiplier()) - 1);
    }

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        preview.Add("StrengthGain", StrengthGain(player));
        return true;
    }
}
