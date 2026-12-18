using System.Linq;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Roka.Powers;

/// <summary>
/// 暗恋 (Secret Crush) - buff on the owner.
/// Each stack: damage dealt +10%, damage taken -10%.
///
/// 暗恋是一个人的事情 rewrites both numbers while it is on the field: no damage reduction at all,
/// and a bigger damage bonus per stack. The rewrite is read straight off the power instead of a static flag,
/// so it ends together with the combat the card was played in (it used to leak into the rest of the run).
/// </summary>
public sealed class SecretCrushPower : PowerModel
{
	/// <summary>Ten percentage points per stack, i.e. ten stacks double the damage.</summary>
	internal const decimal PctPerStack = 0.03m;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		// Power cards (控制欲 / 狐，咬人 / 失恋阵线联盟) are not affected by 暗恋.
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
		decimal stacks = base.Amount;
		OneSidedLovePower? oneSided = base.Owner.Powers.OfType<OneSidedLovePower>().FirstOrDefault();
		decimal bonusPerStack = PctPerStack + (oneSided != null ? oneSided.Amount / 100m : 0m);
		decimal mult = 1m;
		if (dealing)
		{
			mult += stacks * bonusPerStack;
		}
		if (taking && oneSided == null)
		{
			mult -= stacks * PctPerStack;
		}
		return mult < 0m ? 0m : mult;
	}
}
