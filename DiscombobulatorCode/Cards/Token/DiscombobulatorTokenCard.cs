using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace Discombobulator.DiscombobulatorCode.Cards.Token;

[Pool(typeof(TokenCardPool))]
public abstract class DiscombobulatorTokenCard(int cost, CardType type, TargetType target) :
    DiscombobulatorCard(cost, type, CardRarity.Token, target);
