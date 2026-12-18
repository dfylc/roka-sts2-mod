using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Roka.Powers;

/// <summary>
/// 月读状态 - entered for the rest of the run once 美妆 reaches 50 stacks in combat.
///
/// While it is up: 美妆 is spent for energy at the start of every turn (see MakeupPower), one extra card is
/// drawn each turn, and every card you exhaust hands back a stack of 美妆.
/// </summary>
public sealed class TsukuyomiPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldPlayVfx => false;

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		if (player != base.Owner.Player)
		{
			return count;
		}
		return count + 1m;
	}

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		if (card.Owner != base.Owner.Player || base.Owner.IsDead)
		{
			return;
		}
		Flash();
		await Fx.GainMakeup(choiceContext, base.Owner, 1m, this);
	}
}
