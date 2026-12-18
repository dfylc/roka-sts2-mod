using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Roka.Powers;

/// <summary>
/// 心酸 (Heartache) - debuff.
/// At the end of your turn the owner takes damage equal to its stacks, ignoring block.
/// </summary>
public sealed class HeartachePower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || base.Owner.IsDead)
		{
			return;
		}
		// 绫紬芦花的追忆: 心酸 stops hurting its owner and pays out as block instead.
		if (base.Owner.HasPower<RokaMemoryPower>() && base.Amount > 0m)
		{
			await MegaCrit.Sts2.Core.Commands.CreatureCmd.GainBlock(base.Owner, base.Amount, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, null);
			return;
		}
		await Fx.HeartacheTick(choiceContext, base.Owner, base.Amount);
	}
}
