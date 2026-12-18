using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Roka.Powers;

namespace Roka.Cards;

/// <summary>
/// 心如刀割 - 蓝卡, 1c power: every card you exhaust puts 2 层心酸 on every enemy. Innate when upgraded.
/// </summary>
public sealed class HeartCut : CardModel
{
	public HeartCut() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<HeartCutPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Innate);
	}
}

/// <summary>
/// 最佳挚友 - 金卡, 2c power: block you gain from cards is turned into the same amount of 召唤. Innate when upgraded.
/// </summary>
public sealed class BestFriend : CardModel
{
	public BestFriend() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<BestFriendPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Innate);
	}
}
