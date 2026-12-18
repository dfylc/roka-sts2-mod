using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Roka.Powers;

/// <summary>
/// 释然 (Relief) - debuff applied to the owner (usually an enemy).
/// Each stack: damage taken +10%, damage dealt -10%. Permanent, never ticks down.
/// </summary>
public sealed class ReliefPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		// Power cards (控制欲 / 狐，咬人 / 失恋阵线联盟) are not affected by 释然.
		if (Fx.InPowerDamage)
		{
			return 1m;
		}
		if (!props.IsPoweredAttack())
		{
			return 1m;
		}
		bool dealing = dealer != null && dealer == base.Owner;
		bool taking = target != null && target == base.Owner;
		if (!dealing && !taking)
		{
			return 1m;
		}
		decimal delta = base.Amount * SecretCrushPower.PctPerStack;
		// 绫紬芦花的追忆 flips 释然 on its owner: it raises damage dealt and lowers damage taken.
		bool flipped = base.Owner.HasPower<RokaMemoryPower>();
		decimal mult = 1m;
		if (taking)
		{
			mult += flipped ? -delta : delta;
		}
		if (dealing)
		{
			mult += flipped ? delta : -delta;
		}
		return mult < 0m ? 0m : mult;
	}
}
