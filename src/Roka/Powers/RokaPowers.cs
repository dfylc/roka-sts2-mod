using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using Roka.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Roka.Powers;

/// <summary>Base class for powers that fire once at the start of each of your turns.</summary>
public abstract class TurnStartPower : PowerModel
{
	protected virtual bool UsesStacks => true;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => UsesStacks ? PowerStackType.Counter : PowerStackType.Single;

	protected int Stacks => UsesStacks ? base.Amount : 1;

	public sealed override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner.Player)
		{
			return;
		}
		Flash();
		await OnTurnStart(choiceContext, player);
	}

	protected abstract Task OnTurnStart(PlayerChoiceContext choiceContext, Player player);

	protected ICombatState? State => base.Owner.CombatState;

	protected IEnumerable<Creature> Enemies => State?.HittableEnemies ?? Enumerable.Empty<Creature>();
}

/// <summary>心事 / 败犬故事会 - apply 心酸 or 释然 to every enemy at the start of your turn.</summary>
public sealed class WorryPower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		foreach (Creature enemy in Enemies)
		{
			await Fx.GainHeartache(choiceContext, enemy, Stacks, this);
		}
	}
}

/// <summary>决战 - 释然 on every creature at the end of your turn.</summary>
public sealed class FinalBattlePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldPlayVfx => false;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player)
		{
			return;
		}
		ICombatState? state = base.Owner.CombatState;
		if (state == null || base.Amount <= 0m)
		{
			return;
		}
		foreach (Creature creature in state.Creatures.Where(c => c.IsAlive).ToList())
		{
			await Fx.GainRelief(choiceContext, creature, base.Amount, this);
		}
	}
}

/// <summary>败犬故事会 - 释然 on every enemy at the start of your turn.</summary>
public sealed class LoserStoryPower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		foreach (Creature enemy in Enemies)
		{
			await Fx.GainRelief(choiceContext, enemy, Stacks, this);
		}
	}
}

/// <summary>不曾开始的初恋 - every enemy loses 心酸 and gains 释然.</summary>
public sealed class UnstartedFirstLovePower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		foreach (Creature enemy in Enemies.ToList())
		{
			await Fx.GainHeartache(choiceContext, enemy, Stacks, this);
			await Fx.GainRelief(choiceContext, enemy, Stacks, this);
		}
	}
}

/// <summary>美妆博主 - gain 美妆 at the start of your turn.</summary>
public sealed class BeautyBloggerPower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		await Fx.GainMakeup(choiceContext, base.Owner, Stacks, this);
	}
}

/// <summary>败犬形态 - gain 暗恋 and give every enemy 释然 at the start of your turn.</summary>
public sealed class LoserFormPower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		await Fx.GainCrush(choiceContext, base.Owner, Stacks, this);
		foreach (Creature enemy in Enemies)
		{
			await Fx.GainRelief(choiceContext, enemy, Stacks, this);
		}
	}
}

/// <summary>缝缝补补 - summon at the start of your turn.</summary>
public sealed class MendingPower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		await FoxDoll.Summon(choiceContext, player, Stacks, this);
	}
}

/// <summary>小惊喜 - a random point of strength / dexterity / 暗恋 / 美妆 every turn.</summary>
public sealed class LittleSurprisePower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		for (int i = 0; i < Stacks; i++)
		{
			await Roll(choiceContext);
		}
	}

	private async Task Roll(PlayerChoiceContext choiceContext)
	{
		Player? roller = base.Owner.Player;
		if (roller == null)
		{
			return;
		}
		switch (Fx.Cards(roller).NextInt(4))
		{
		case 0:
			await PowerCmd.Apply<StrengthPower>(choiceContext, base.Owner, 1m, base.Owner, null);
			break;
		case 1:
			await PowerCmd.Apply<DexterityPower>(choiceContext, base.Owner, 1m, base.Owner, null);
			break;
		case 2:
			await Fx.GainCrush(choiceContext, base.Owner, 1m, this);
			break;
		default:
			await Fx.GainMakeup(choiceContext, base.Owner, 1m, this);
			break;
		}
	}
}

/// <summary>开箱活动 - gain 美妆, or a random 脸红 / 心跳 in hand.</summary>
public sealed class UnboxingPower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		for (int i = 0; i < Stacks; i++)
		{
			await Fx.GainMakeup(choiceContext, base.Owner, 1m, this);
			await Fx.AddRandomStatus(choiceContext, player, State, 1);
		}
	}
}

/// <summary>补妆 - add a 粉底液 to your hand each turn, like Infinite Blades.</summary>
public sealed class TouchUpPower : TurnStartPower
{
	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		await Fx.AddToken<Foundation>(choiceContext, player, State, Stacks);
	}
}

/// <summary>
/// 断舍离 - once per turn, if you have 美妆 you may exhaust a card from your hand.
/// Uses the Late hook because it needs a player choice.
/// </summary>
public sealed class LetGoPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner.Player || Fx.Makeup(base.Owner) <= 0)
		{
			return;
		}
		Flash();
		for (int i = 0; i < base.Amount; i++)
		{
			await Fx.ExhaustChosen(choiceContext, player, this, null, optional: true);
		}
	}
}

/// <summary>
/// 生长痛 / 心潮澎湃 - react whenever an enemy loses 心酸 or gains 释然.
/// </summary>
public sealed class GrowingPainsPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (!IsTrigger(power, amount))
		{
			return;
		}
		Creature victim = power.Owner;
		if (victim.IsDead)
		{
			return;
		}
		Flash();
		await CreatureCmd.Damage(choiceContext, victim, base.Amount, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, (CardModel?)null, (CardPlay?)null);
	}

	internal static bool IsTrigger(PowerModel power, decimal amount)
	{
		Creature target = power.Owner;
		if (target.Side != CombatSide.Enemy)
		{
			return false;
		}
		// Hooked to the number of times the power is applied, not to the number of layers:
		// one application event loses the enemy a flat amount of HP no matter how many layers it adds.
		if (power is HeartachePower || power is ReliefPower)
		{
			return amount > 0m;
		}
		return false;
	}
}

/// <summary>心潮澎湃 - gain block whenever you lose 暗恋 or gain 释然.</summary>
public sealed class HeartSurgePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		// 后来 stands in for 暗恋 in 绽放形态, so it counts as 暗恋 here too. 释然 is checked on the enemy
		// side (applier == us), so there is deliberately no "power.Owner != base.Owner" early return.
		bool gainedCrush = (power is SecretCrushPower || power is HoulaiPower) && amount > 0m && power.Owner == base.Owner;
		bool gaveRelief = power is ReliefPower && amount > 0m && applier == base.Owner;
		if (!gainedCrush && !gaveRelief)
		{
			return;
		}
		Flash();
		await CreatureCmd.GainBlock(base.Owner, base.Amount, ValueProp.Move, null);
	}
}

/// <summary>心动 - the first time each turn you gain/lose 暗恋 or 释然, draw a card.</summary>
public sealed class HeartbeatPower : PowerModel
{
	private bool _usedThisTurn;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner.Player)
		{
			_usedThisTurn = false;
		}
	}

	public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (_usedThisTurn || power.Owner != base.Owner || amount == 0m)
		{
			return;
		}
		if (power is not SecretCrushPower && power is not ReliefPower && power is not HoulaiPower)
		{
			return;
		}
		_usedThisTurn = true;
		Flash();
		Player? player = base.Owner.Player;
		if (player != null)
		{
			await CardPileCmd.Draw(choiceContext, base.Amount, player);
		}
	}
}

/// <summary>狐，咬人 - at the end of your turn the doll bites every enemy for its HP.</summary>
public sealed class FoxBitePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player)
		{
			return;
		}
		decimal damage = base.Amount;
		ICombatState? state = base.Owner.CombatState;
		if (damage <= 0m || state == null)
		{
			return;
		}
		Flash();
		foreach (Creature enemy in state.HittableEnemies.ToList())
		{
			await Fx.PowerDamage(choiceContext, enemy, damage, base.Owner);
		}
	}
}

/// <summary>狐，保护 - at the start of your turn gain block equal to half the doll's HP.</summary>
public sealed class FoxProtectPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner.Player)
		{
			return;
		}
		decimal block = FoxDoll.Hp(base.Owner.Player) * base.Amount * 0.5m;
		if (block <= 0m)
		{
			return;
		}
		Flash();
		await CreatureCmd.GainBlock(base.Owner, block, ValueProp.Move, null);
	}
}

/// <summary>狐，屯粮 - at the end of your turn choose cards in hand to keep.</summary>
public sealed class FoxHoardingPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	/// <summary>
	/// The hand is flushed in EndPlayerTurnPhaseTwo, and every AfterSideTurnEnd* hook fires after that flush,
	/// so the choice has to be made from BeforeSideTurnEnd (phase one) to still see the cards.
	/// </summary>
	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || !FoxDoll.Alive(base.Owner.Player) || base.Amount <= 0)
		{
			return;
		}
		Player? player = base.Owner.Player;
		if (player?.PlayerCombatState == null)
		{
			return;
		}
		List<CardModel> hand = player.PlayerCombatState.Hand.Cards
			.Where(c => !c.ShouldRetainThisTurn)
			.ToList();
		if (hand.Count == 0)
		{
			return;
		}
		Flash();
		// Up to Amount cards, not exactly that many: the old fixed count forced the player to keep filling the
		// quota even when only one card was worth holding. A min/max range also stops the selector from
		// auto-confirming, which is what made the choice vanish whenever the offerable cards equalled the
		// quota (RequireManualConfirmation is only set when min != max).
		int count = Math.Min((int)base.Amount, hand.Count);
		IEnumerable<CardModel> picked = await CardSelectCmd.FromHand(
			context: choiceContext,
			player: player,
			prefs: new CardSelectorPrefs(new LocString("card_selection", "ROKA_RETAIN_UP_TO"), 0, count),
			filter: null,
			source: this);
		foreach (CardModel card in picked.ToList())
		{
			CardCmd.ApplySingleTurnRetain(card);
		}
	}
}

/// <summary>
/// 暗恋是一个人的事情 - while this power is on the player it rewrites how 暗恋 works (no damage reduction,
/// bigger damage bonus per stack). SecretCrushPower reads the power itself, so nothing has to be stored and
/// the rewrite disappears with the combat it was played in.
/// </summary>
public sealed class OneSidedLovePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldPlayVfx => false;
}

/// <summary>梅雨季 - every 心酸 settle happens twice. The extra tick lives in Fx.HeartacheTick.</summary>
public sealed class RainySeasonPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldPlayVfx => false;
}

/// <summary>
/// 失恋阵线联盟 - the doll is on the field, so at the end of your turn it burns off one debuff
/// layer, and any damage the doll takes is mirrored onto every enemy.
/// </summary>
public sealed class HeartbreakAlliancePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldPlayVfx => false;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || !FoxDoll.Alive(base.Owner.Player))
		{
			return;
		}
		// Same 净化 rules as the relic (Fx.CleanableDebuffs): wipe one debuff entirely, a negative 力量/敏捷 counts,
		// and 心酸/释然 stay put while 追忆 flips them into boons.
		List<PowerModel> debuffs = Fx.CleanableDebuffs(base.Owner);
		if (debuffs.Count == 0)
		{
			return;
		}
		Flash();
		// One extra debuff per stacked copy of 失恋阵线联盟.
		for (int i = 0; i < base.Amount && debuffs.Count > 0; i++)
		{
			int pick = Fx.Selection(base.Owner.Player!).NextInt(debuffs.Count);
			await PowerCmd.Remove(debuffs[pick]);
			debuffs.RemoveAt(pick);
		}
	}

	/// <remarks>
	/// Hooked on the HP change instead of AfterDamageReceived: the latter is skipped for a target that dies
	/// from the hit (CreatureCmd only calls it when <c>!WasTargetKilled || !IsDead</c>), so a doll killed by a
	/// single blow never reflected. The HP change fires for the lethal hit as well, and the extra one that
	/// Kill would report is skipped because the doll's HP is already 0 by then.
	/// </remarks>
	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		// Only *your* doll feeds the reflection: in co-op the other 芦花's doll makes its own damage count,
		// and matching on the monster type alone made both copies fire for either doll.
		if (delta >= 0m || creature.Monster is not FoxDollMonster || creature.PetOwner != base.Owner.Player)
		{
			return;
		}
		int reflected = (int)(-delta);
		ICombatState? state = base.Owner.CombatState;
		if (reflected <= 0 || state == null)
		{
			return;
		}
		Flash();
		PlayerChoiceContext context = new BlockingPlayerChoiceContext();
		foreach (Creature enemy in state.HittableEnemies.ToList())
		{
			await Fx.PowerDamage(context, enemy, reflected, base.Owner);
		}
	}
}

/// <summary>
/// 绫紬芦花的追忆 - each turn start the owner gains 1 暗恋 / 美妆 / 心酸 / 释然.
/// While it is up, 释然 is inverted (see <see cref="ReliefPower"/>) and 心酸 pays out as block
/// instead of damage (see <see cref="HeartachePower"/>).
/// </summary>
public sealed class RokaMemoryPower : TurnStartPower
{
	public override bool ShouldPlayVfx => false;

	protected override async Task OnTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		await Fx.GainCrush(choiceContext, base.Owner, Stacks, this);
		await Fx.GainMakeup(choiceContext, base.Owner, Stacks, this);
		await Fx.GainHeartache(choiceContext, base.Owner, Stacks, this);
		await Fx.GainRelief(choiceContext, base.Owner, Stacks, this);
	}
}
