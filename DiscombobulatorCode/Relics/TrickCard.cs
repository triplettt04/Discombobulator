using Discombobulator.DiscombobulatorCode.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics;

public class TrickCard() : DiscombobulatorRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Rare;

    //Logic covered in RerollCmd.Reroll
}