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
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace Roka.Powers;

/// <summary>
/// 控制欲 (Possessiveness) - 蓝卡能力. Every 召唤 also hits all enemies for the same amount.
/// The summon itself is announced by <see cref="FoxDoll.Summon"/>.
/// </summary>
public sealed class ControlPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldPlayVfx => false;

	public async Task OnSummoned(PlayerChoiceContext choiceContext, decimal amount)
	{
		ICombatState? state = base.Owner.CombatState;
		if (state == null || amount <= 0m || base.Owner.IsDead)
		{
			return;
		}
		// Flat damage per 召唤: the card's own number is the damage, no longer multiplied by how much was summoned.
		decimal damage = base.Amount;
		Flash();
		foreach (Creature enemy in state.HittableEnemies.ToList())
		{
			if (enemy.IsAlive)
			{
				await Fx.PowerDamage(choiceContext, enemy, damage, base.Owner);
			}
		}
	}
}

/// <summary>
/// 我怎么能成为你的恋人，不行不行！（也不是不行） - 金卡能力. Every card you play summons 1.
/// </summary>
public sealed class LoverSummonPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldPlayVfx => false;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		Player? player = base.Owner.Player;
		if (player == null || cardPlay.Card?.Owner != player || base.Owner.IsDead)
		{
			return;
		}
		Flash();
		await FoxDoll.Summon(choiceContext, player, base.Amount, this);
	}
}

/// <summary>
/// 绝不认输 - the second half of the card: when the fight is won the player's HP goes back to full.
/// The power is applied by the card and dies with the combat, exactly like 美妆 does.
/// </summary>
public sealed class NeverGiveUpPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldPlayVfx => false;

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		Creature owner = base.Owner;
		if (owner.MaxHp <= owner.CurrentHp)
		{
			return;
		}
		await CreatureCmd.SetCurrentHp(owner, owner.MaxHp);
	}
}

/// <summary>
/// 后来 (Afterwards) - what 暗恋 and 释然 turn into once the run reaches 绽放形态.
/// Effect is identical to 暗恋: +5% damage dealt and -5% damage taken per stack.
/// </summary>
public sealed class HoulaiPower : PowerModel
{
	internal const decimal PctPerStack = 0.03m;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, MegaCrit.Sts2.Core.ValueProps.ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		// Power cards (控制欲 / 狐，咬人 / 失恋阵线联盟) are not affected by 后来.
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

/// <summary>
/// 绽放形态 (Blossom) - the second evolution of 美妆, entered when 月读形态 fills the bar a second time.
///
/// It keeps everything 月读形态 did (extra draw, 美妆 on exhaust) and adds: a 蜕变 every turn, immunity to
/// 心酸 damage, and turning every 暗恋/释然 into 后来 (see <see cref="Fx"/>).
/// </summary>
public sealed class BlossomPower : PowerModel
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

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner.Player || base.Owner.IsDead)
		{
			return;
		}
		Flash();
		await Fx.AddToken<Cards.MetamorphosisRoka>(choiceContext, player, base.Owner.CombatState, 1);
	}
}
