using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Roka.Powers;

/// <summary>
/// 心如刀割 (Heartcut) - 蓝卡能力. Every card you exhaust puts 2 层心酸 on every enemy.
/// </summary>
public sealed class HeartCutPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldPlayVfx => false;

	public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
	{
		ICombatState? state = base.Owner.CombatState;
		if (state == null || base.Owner.IsDead)
		{
			return;
		}
		Flash();
		List<Creature> targets = state.HittableEnemies.Where(e => e.IsAlive).ToList();
		if (targets.Count > 0)
		{
			await PowerCmd.Apply<HeartachePower>(choiceContext, targets, 2m * base.Amount, base.Owner, null);
		}
	}
}

/// <summary>
/// 最佳挚友 (Best Friend) - 金卡能力. Block that a *card* gives you turns into that much 召唤
/// instead: the block is cancelled in <see cref="ModifyBlockAdditive"/> after the summon has already
/// been announced in <see cref="BeforeBlockGained"/> (which runs first and still sees the unmodified
/// amount).
///
/// Only card-sourced block converts (<c>cardSource</c> non-null). Block that comes from a power such
/// as 狐，保护 would otherwise feed itself: the summon raises the doll's max HP, 狐，保护 then grants
/// block equal to the doll's HP, that block turns into another summon, and the two compound every turn.
/// </summary>
public sealed class BestFriendPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldPlayVfx => false;

	/// <summary>True when this block really comes from one of the owner's own cards.</summary>
	private bool Converts(CardModel? cardSource)
	{
		return cardSource != null && cardSource.Owner == base.Owner.Player;
	}

	public override async Task BeforeBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
	{
		if (creature != base.Owner || amount <= 0m || !Converts(cardSource))
		{
			return;
		}
		Player? player = base.Owner.Player;
		if (player == null)
		{
			return;
		}
		Flash();
		await FoxDoll.Summon(new BlockingPlayerChoiceContext(), player, amount, this);
	}

	public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
	{
		// Cancel exactly the block that BeforeBlockGained turned into a summon. Returning the
		// negative of the incoming amount keeps this order-proof: BeforeBlockGained always runs
		// first inside CreatureCmd.GainBlock, so every gain we converted is one we zero here too.
		// Power-sourced block (狐，保护 etc.) is left alone, matching the check in BeforeBlockGained.
		return target == base.Owner && Converts(cardSource) ? -block : 0m;
	}
}
